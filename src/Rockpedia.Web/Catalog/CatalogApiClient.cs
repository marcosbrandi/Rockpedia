using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Rockpedia.Web.Catalog;

/// <summary>Typed client for the catalog API. Writes fail closed with 404
/// outside Development; that case gets a clear message. Catalog reads
/// automatically ask for unpublished records while admin mode is on
/// (<c>includeUnpublished=true</c>, honored by the API only in
/// Development), so editors and detail pages see Draft/Archived records
/// on the same pages; with admin mode off reads stay visitor-scoped.</summary>
public sealed class CatalogApiClient(HttpClient http, CatalogPermissions permissions)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<T?> GetAsync<T>(string url, bool includeUnpublished = true)
    {
        using var response = await http.GetAsync(
            WithUnpublished(url, includeUnpublished));
        return await ReadAsync<T>(response, isWrite: false);
    }

    public async Task<List<T>> GetListAsync<T>(
        string url, bool includeUnpublished = true) =>
        await GetAsync<List<T>>(url, includeUnpublished) ?? [];

    private string WithUnpublished(string url, bool includeUnpublished)
    {
        if (!includeUnpublished || !permissions.CanEditCatalog ||
            !url.StartsWith("/api/catalog/", StringComparison.Ordinal) ||
            url.Contains("includeUnpublished", StringComparison.Ordinal))
        {
            return url;
        }

        var separator = url.Contains('?') ? '&' : '?';
        return $"{url}{separator}includeUnpublished=true";
    }


    /// <summary>GET that returns null on 404 instead of throwing, for
    /// optional resources such as the primary image metadata.</summary>
    public async Task<T?> TryGetAsync<T>(string url)
    {
        using var response = await http.GetAsync(WithUnpublished(url, true));
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return default;
        }

        return await ReadAsync<T>(response, isWrite: false);
    }

    /// <summary>Multipart upload (primary image) with an optional credit
    /// note form field.</summary>
    public async Task<T?> UploadImageAsync<T>(
        string url, byte[] content, string fileName, string contentType,
        string? creditNote, string? caption = null)
    {
        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(content);
        fileContent.Headers.ContentType =
            new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
        form.Add(fileContent, "file", fileName);
        if (!string.IsNullOrWhiteSpace(creditNote))
        {
            form.Add(new StringContent(creditNote), "creditNote");
        }

        if (!string.IsNullOrWhiteSpace(caption))
        {
            form.Add(new StringContent(caption), "caption");
        }

        using var response = await http.PostAsync(url, form);
        return await ReadAsync<T>(response, isWrite: true);
    }

    public async Task<T?> PostAsync<T>(string url, object? body = null)
    {
        using var response = body is null
            ? await http.PostAsync(url, null)
            : await http.PostAsJsonAsync(url, body, JsonOptions);
        return await ReadAsync<T>(response, isWrite: true);
    }

    public async Task<T?> PutAsync<T>(string url, object body)
    {
        using var response = await http.PutAsJsonAsync(url, body, JsonOptions);
        return await ReadAsync<T>(response, isWrite: true);
    }

    public async Task DeleteAsync(string url)
    {
        using var response = await http.DeleteAsync(url);
        await ReadAsync<object>(response, isWrite: true);
    }

    private static async Task<T?> ReadAsync<T>(HttpResponseMessage response, bool isWrite)
    {
        if (response.IsSuccessStatusCode)
        {
            if (response.StatusCode == HttpStatusCode.NoContent ||
                response.Content.Headers.ContentLength == 0)
            {
                return default;
            }

            return await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        }

        if (isWrite && response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new CatalogApiException(
                "Writes are only available in the Development environment. " +
                "This deployment rejected the change (404).");
        }

        var detail = await TryReadProblemDetailAsync(response);
        throw new CatalogApiException(detail ??
            $"Request failed with status {(int)response.StatusCode} ({response.StatusCode}).");
    }

    private static async Task<string?> TryReadProblemDetailAsync(HttpResponseMessage response)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsDto>(JsonOptions);
            return problem?.Detail ?? problem?.Title;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record ProblemDetailsDto(string? Title, string? Detail, int? Status);
}

public sealed class CatalogApiException(string message) : Exception(message);
