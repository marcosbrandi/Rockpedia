using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Rockpedia.Application.Ingestion;
using Rockpedia.Domain.Common;

namespace Rockpedia.Infrastructure.Ingestion;

/// <summary>
/// OpenAI-compatible chat-completions client pointed at the owner's
/// AI-Gateway. Base URL, API key and model come from host configuration
/// (Ingestion:LlmBaseUrl/LlmApiKey/LlmModel); nothing is stored in the
/// repository and a missing configuration fails closed.
/// </summary>
public sealed class AiGatewayLlmClient(HttpClient httpClient, IngestionLlmOptions options)
    : IIngestionLlmClient
{
    public async Task<JsonObject> ChatAsync(
        JsonArray messages, JsonArray tools, CancellationToken cancellationToken)
    {
        if (!options.IsConfigured)
            throw new DomainException(IngestionLlmOptions.NotConfiguredMessage);
        var baseUrl = options.BaseUrl!.Trim().TrimEnd('/');
        var url = baseUrl.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase)
            ? baseUrl
            : $"{baseUrl}/chat/completions";
        var payload = new JsonObject
        {
            ["model"] = options.Model,
            ["messages"] = messages.DeepClone(),
            ["tools"] = tools.DeepClone(),
            ["tool_choice"] = "auto",
            ["temperature"] = 0.2,
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(
                payload.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", options.ApiKey);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));
        HttpResponseMessage response;
        try { response = await httpClient.SendAsync(request, timeout.Token); }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        { throw new DomainException("AI-Gateway request timed out after 5 minutes."); }
        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(timeout.Token);
            if (!response.IsSuccessStatusCode)
                throw new DomainException(
                    $"AI-Gateway returned {(int)response.StatusCode}: {Truncate(body, 500)}");
            JsonNode? root;
            try { root = JsonNode.Parse(body); }
            catch (JsonException ex)
            { throw new DomainException($"AI-Gateway returned invalid JSON: {ex.Message}"); }
            var message = (root as JsonObject)?["choices"]?[0]?["message"] as JsonObject
                ?? throw new DomainException("AI-Gateway response has no assistant message.");
            return message;
        }
    }

    private static string Truncate(string value, int max) =>
        value.Length <= max ? value : value[..max];
}

/// <summary>
/// Read-only fetch_url tool implementation: http/https only, DNS resolved
/// and checked against private/loopback/link-local ranges (SSRF guard),
/// redirects revalidated hop by hop, 15s timeout, 512 KB cap, HTML
/// reduced to text.
/// </summary>
public sealed partial class GuardedWebFetcher(HttpClient httpClient) : IIngestionWebFetcher
{
    private const int MaxBytes = 512 * 1024;
    private const int MaxTextLength = 20_000;
    private const int MaxRedirects = 3;

    public async Task<string> FetchTextAsync(string url, CancellationToken cancellationToken)
    {
        var current = ValidateUrl(url);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        for (var hop = 0; hop <= MaxRedirects; hop++)
        {
            await EnsurePublicHostAsync(current, timeout.Token);
            using var request = new HttpRequestMessage(HttpMethod.Get, current);
            request.Headers.UserAgent.ParseAdd("Rockpedia-Ingestion/1.0");
            HttpResponseMessage response;
            try
            {
                response = await httpClient.SendAsync(
                    request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            { throw new DomainException($"Fetching {current} timed out."); }
            using (response)
            {
                if ((int)response.StatusCode is >= 300 and < 400 &&
                    response.Headers.Location is { } location)
                {
                    current = ValidateUrl(new Uri(current, location).ToString());
                    continue;
                }
                if (!response.IsSuccessStatusCode)
                    throw new DomainException(
                        $"Fetching {current} returned {(int)response.StatusCode}.");
                var bytes = await ReadCappedAsync(response, timeout.Token);
                var text = Encoding.UTF8.GetString(bytes);
                var mediaType = response.Content.Headers.ContentType?.MediaType ?? "";
                if (mediaType.Contains("html", StringComparison.OrdinalIgnoreCase) ||
                    text.TrimStart().StartsWith('<'))
                    text = HtmlToText(text);
                text = WhitespaceRegex().Replace(text, " ").Trim();
                return text.Length <= MaxTextLength ? text : text[..MaxTextLength];
            }
        }
        throw new DomainException($"Fetching {url} exceeded {MaxRedirects} redirects.");
    }

    private static Uri ValidateUrl(string url)
    {
        if (!Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            string.IsNullOrWhiteSpace(uri.Host))
            throw new DomainException($"URL '{url}' must be an absolute http/https URL.");
        if (!string.IsNullOrEmpty(uri.UserInfo))
            throw new DomainException("URLs with embedded credentials are not allowed.");
        return uri;
    }

    private static async Task EnsurePublicHostAsync(Uri uri, CancellationToken cancellationToken)
    {
        IPAddress[] addresses;
        if (IPAddress.TryParse(uri.Host, out var literal))
            addresses = [literal];
        else
        {
            try { addresses = await Dns.GetHostAddressesAsync(uri.Host, cancellationToken); }
            catch (SocketException ex)
            { throw new DomainException($"Cannot resolve host '{uri.Host}': {ex.Message}"); }
        }
        if (addresses.Length == 0 || addresses.Any(IsPrivateOrReserved))
            throw new DomainException(
                $"Host '{uri.Host}' resolves to a non-public address; fetch refused.");
    }

    internal static bool IsPrivateOrReserved(IPAddress address)
    {
        if (IPAddress.IsLoopback(address)) return true;
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        var bytes = address.GetAddressBytes();
        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            return bytes[0] == 10 ||
                   bytes[0] == 127 ||
                   bytes[0] == 0 ||
                   (bytes[0] == 172 && bytes[1] is >= 16 and <= 31) ||
                   (bytes[0] == 192 && bytes[1] == 168) ||
                   (bytes[0] == 169 && bytes[1] == 254) ||
                   (bytes[0] == 100 && bytes[1] is >= 64 and <= 127) ||
                   bytes[0] >= 224;
        }
        return address.IsIPv6LinkLocal || address.IsIPv6SiteLocal ||
               address.IsIPv6Multicast || bytes[0] == 0xfc || bytes[0] == 0xfd;
    }

    private static async Task<byte[]> ReadCappedAsync(
        HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > MaxBytes)
            {
                buffer.Write(chunk, 0, (int)Math.Min(read, MaxBytes - buffer.Length));
                break;
            }
            buffer.Write(chunk, 0, read);
        }
        return buffer.ToArray();
    }

    private static string HtmlToText(string html)
    {
        var withoutScripts = ScriptStyleRegex().Replace(html, " ");
        var withoutTags = TagRegex().Replace(withoutScripts, " ");
        return WebUtility.HtmlDecode(withoutTags);
    }

    [GeneratedRegex(@"<(script|style)[^>]*>.*?</\1>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex ScriptStyleRegex();
    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex TagRegex();
    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
