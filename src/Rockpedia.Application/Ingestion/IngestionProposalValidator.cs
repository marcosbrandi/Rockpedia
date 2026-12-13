using System.Text.Json;
using System.Text.Json.Nodes;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Ingestion;

namespace Rockpedia.Application.Ingestion;

public sealed record ValidatedProposalItem(
    string ClientRef, IngestionItemKind Kind, string Summary, string PayloadJson,
    JsonObject Payload, string? SourceTitle, string? SourceUrl,
    DateOnly? SourceAccessedDate, string? Confidence, Guid? DuplicateOfId,
    string? Conflict);

/// <summary>
/// Server-side validation of the agent's structured output. The agent is
/// never trusted: unknown kinds, missing required payload fields, sources
/// without an http/https URL and oversized proposals fail the run.
/// </summary>
public static class IngestionProposalValidator
{
    public const int MaxItems = 200;

    public static IReadOnlyList<ValidatedProposalItem> Validate(string content)
    {
        var json = ExtractJson(content);
        JsonNode? root;
        try { root = JsonNode.Parse(json); }
        catch (JsonException ex) { throw new DomainException($"Agent output is not valid JSON: {ex.Message}"); }
        if (root is not JsonObject obj || obj["items"] is not JsonArray items)
            throw new DomainException("Agent output must be a JSON object with an 'items' array.");
        if (items.Count > MaxItems)
            throw new DomainException($"Agent output has {items.Count} items; the limit is {MaxItems}.");

        var result = new List<ValidatedProposalItem>();
        var refs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var node in items)
        {
            if (node is not JsonObject item)
                throw new DomainException("Each proposal item must be a JSON object.");
            var clientRef = RequiredString(item, "clientRef");
            if (!refs.Add(clientRef))
                throw new DomainException($"Duplicate clientRef '{clientRef}' in agent output.");
            var kind = IngestionStorageValues.ParseItemKind(RequiredString(item, "kind"));
            var summary = RequiredString(item, "summary");
            if (item["payload"] is not JsonObject payload)
                throw new DomainException($"Item '{clientRef}' must carry a 'payload' object.");
            ValidatePayload(clientRef, kind, payload);

            string? sourceTitle = null, sourceUrl = null;
            DateOnly? accessed = null;
            if (item["source"] is JsonObject source)
            {
                sourceTitle = OptionalString(source, "title");
                sourceUrl = OptionalString(source, "url");
                var accessedText = OptionalString(source, "accessedDate");
                if (accessedText is not null &&
                    DateOnly.TryParseExact(accessedText, "yyyy-MM-dd", out var parsed))
                    accessed = parsed;
            }
            if (sourceUrl is null || !Uri.TryCreate(sourceUrl, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new DomainException(
                    $"Item '{clientRef}' has no source with an absolute http/https URL; " +
                    "a claim without a source is not proposed.");

            Guid? duplicateOf = null;
            var duplicateText = OptionalString(item, "duplicateOfId");
            if (duplicateText is not null)
            {
                if (!Guid.TryParse(duplicateText, out var parsed) || parsed == Guid.Empty)
                    throw new DomainException($"Item '{clientRef}' has an invalid duplicateOfId.");
                duplicateOf = parsed;
            }

            result.Add(new ValidatedProposalItem(
                clientRef, kind, summary, payload.ToJsonString(), payload,
                sourceTitle, sourceUrl, accessed,
                OptionalString(item, "confidence"), duplicateOf,
                OptionalString(item, "conflict")));
        }
        return result;
    }

    private static void ValidatePayload(string clientRef, IngestionItemKind kind, JsonObject payload)
    {
        switch (kind)
        {
            case IngestionItemKind.ArtistDetails:
                if (payload.Count == 0) throw Missing(clientRef, "at least one descriptive field");
                break;
            case IngestionItemKind.Person:
                RequireAny(clientRef, payload, "birthName", "name");
                break;
            case IngestionItemKind.Title:
                RequiredString(payload, "name", clientRef);
                RequiredString(payload, "titleTypeCode", clientRef);
                break;
            case IngestionItemKind.Song:
                RequiredString(payload, "name", clientRef);
                break;
            case IngestionItemKind.LineUp:
                RequiredString(payload, "name", clientRef);
                break;
            case IngestionItemKind.LineUpMember:
                RequireAny(clientRef, payload, "lineUpRef", "lineUpId");
                RequireAny(clientRef, payload, "personRef", "personId", "personName");
                break;
            case IngestionItemKind.Credit:
                RequireAny(clientRef, payload, "titleRef", "titleId", "songRef", "songId");
                RequireAny(clientRef, payload, "personRef", "personId", "personName");
                RequiredString(payload, "roleName", clientRef);
                break;
            case IngestionItemKind.Evidence:
                RequireAny(clientRef, payload, "targetRef", "targetId");
                break;
        }
        foreach (var dateField in new[]
                 { "formedDate", "endedDate", "birthDate", "deathDate",
                   "originalReleaseDate", "startDate", "endDate" })
        {
            if (payload[dateField] is { } node) ParsePartialDate(node, clientRef, dateField);
        }
    }

    /// <summary>Q6 partial date from a string ("1970", "1970-02") or an
    /// object {value, precision}. Invalid values are validation errors.</summary>
    public static PartialDate? ParsePartialDate(JsonNode? node, string clientRef, string field)
    {
        if (node is null) return null;
        try
        {
            if (node is JsonValue value && value.TryGetValue<string>(out var text))
                return string.IsNullOrWhiteSpace(text) ? null : PartialDate.Parse(text);
            if (node is JsonObject obj)
            {
                var dateValue = OptionalString(obj, "value");
                return dateValue is null ? null
                    : PartialDate.Parse(dateValue, OptionalString(obj, "precision"));
            }
        }
        catch (DomainException ex)
        {
            throw new DomainException($"Item '{clientRef}' field '{field}': {ex.Message}");
        }
        throw new DomainException($"Item '{clientRef}' field '{field}' must be a partial date.");
    }

    public static string? OptionalString(JsonObject obj, string name) =>
        obj[name] is JsonValue value && value.TryGetValue<string>(out var text) &&
        !string.IsNullOrWhiteSpace(text) ? text.Trim() : null;

    public static Guid? OptionalGuid(JsonObject obj, string name, string clientRef)
    {
        var text = OptionalString(obj, name);
        if (text is null) return null;
        if (!Guid.TryParse(text, out var id) || id == Guid.Empty)
            throw new DomainException($"Item '{clientRef}' field '{name}' is not a valid id.");
        return id;
    }

    private static string RequiredString(JsonObject obj, string name, string? clientRef = null) =>
        OptionalString(obj, name) ?? throw Missing(clientRef ?? "?", name);

    private static void RequireAny(string clientRef, JsonObject payload, params string[] names)
    {
        if (!names.Any(name => OptionalString(payload, name) is not null))
            throw Missing(clientRef, string.Join(" or ", names));
    }

    private static DomainException Missing(string clientRef, string field) =>
        new($"Item '{clientRef}' is missing required field '{field}'.");

    private static string ExtractJson(string content)
    {
        var text = content.Trim();
        if (text.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewline = text.IndexOf('\n');
            var lastFence = text.LastIndexOf("```", StringComparison.Ordinal);
            if (firstNewline >= 0 && lastFence > firstNewline)
                text = text[(firstNewline + 1)..lastFence].Trim();
        }
        return text;
    }
}
