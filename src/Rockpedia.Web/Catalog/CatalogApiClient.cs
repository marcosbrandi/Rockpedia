using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Rockpedia.Web.Catalog;

/// <summary>Typed client for the catalog API. Writes fail closed with 404
/// outside Development; that case gets a clear message.</summary>
public sealed class CatalogApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<T?> GetAsync<T>(string url)
    {
        using var response = await http.GetAsync(url);
        return await ReadAsync<T>(response, isWrite: false);
    }

    public async Task<List<T>> GetListAsync<T>(string url) =>
        await GetAsync<List<T>>(url) ?? [];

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
