using System.Text.Json;
using System.Text.Json.Nodes;
using Rockpedia.Application.Agents;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Ingestion;

namespace Rockpedia.Application.Ingestion;

/// <summary>
/// Executes one ingestion run in the background: loads the recorded agent
/// definition version as the system prompt, calls the AI-Gateway
/// (OpenAI-compatible) with read-only tools only (catalog_search for
/// dedupe, fetch_url for sources the agent names — no write tool exists),
/// validates the structured proposal server-side, marks duplicates and
/// persists items for Admin checkbox review. The agent never writes the
/// catalog.
/// </summary>
public sealed class IngestionExecutionService(
    IIngestionStore store, IAgentDefinitionStore agentStore,
    IIngestionLlmClient llmClient, IIngestionWebFetcher webFetcher,
    IngestionLlmOptions llmOptions, TimeProvider timeProvider)
{
    private const int MaxToolRounds = 8;

    public async Task ExecuteAsync(Guid runId, CancellationToken cancellationToken)
    {
        var run = await store.FindRunAsync(runId, cancellationToken);
        if (run is null || run.Status != IngestionRunStatus.Pending) return;
        var sequence = await store.NextEventSequenceAsync(runId, cancellationToken);

        async Task LogAsync(string message)
        {
            store.AddEvent(IngestionRunEvent.Create(
                runId, sequence++, message, timeProvider.GetUtcNow()));
            await store.SaveAsync(cancellationToken);
        }

        try
        {
            if (!llmOptions.IsConfigured)
                throw new DomainException(IngestionLlmOptions.NotConfiguredMessage);
            var definition = await agentStore.FindByKeyAsync(run.AgentKey, cancellationToken)
                ?? throw new DomainException($"Agent '{run.AgentKey}' not found.");
            var version = await agentStore.FindVersionAsync(
                definition.Id, run.AgentVersion, cancellationToken)
                ?? throw new DomainException(
                    $"Agent '{run.AgentKey}' version {run.AgentVersion} not found.");

            run.MarkRunning(timeProvider.GetUtcNow());
            await LogAsync(
                $"Researching {run.TargetType.ToStorageValue()} '{run.TargetName}' " +
                $"with {run.AgentKey} v{run.AgentVersion} via AI-Gateway ({llmOptions.Model}).");

            var messages = new JsonArray
            {
                new JsonObject
                {
                    ["role"] = "system",
                    ["content"] = version.MarkdownContent + "\n\n" + OutputContract,
                },
                new JsonObject
                {
                    ["role"] = "user",
                    ["content"] =
                        $"Target {run.TargetType.ToStorageValue()}: \"{run.TargetName}\" " +
                        $"(catalog id {run.TargetId}). Research it now. Use " +
                        "catalog_search before proposing any person/title/song, and " +
                        "fetch_url to read sources you cite. Return only the JSON " +
                        "proposal object.",
                },
            };
            var tools = ToolDefinitions();
            string? finalContent = null;
            for (var round = 0; round <= MaxToolRounds; round++)
            {
                var assistant = await llmClient.ChatAsync(messages, tools, cancellationToken);
                messages.Add(assistant.DeepClone());
                if (assistant["tool_calls"] is JsonArray toolCalls && toolCalls.Count > 0)
                {
                    if (round == MaxToolRounds)
                        throw new DomainException("Agent exceeded the tool-call limit.");
                    foreach (var call in toolCalls.OfType<JsonObject>())
                    {
                        var result = await ExecuteToolAsync(call, LogAsync, cancellationToken);
                        messages.Add(new JsonObject
                        {
                            ["role"] = "tool",
                            ["tool_call_id"] = call["id"]?.GetValue<string>() ?? "",
                            ["content"] = result,
                        });
                    }
                    continue;
                }
                finalContent = assistant["content"]?.GetValue<string>();
                break;
            }
            if (string.IsNullOrWhiteSpace(finalContent))
                throw new DomainException("Agent returned no proposal content.");

            // Cancelled while researching: discard the proposal.
            var current = await store.FindRunAsync(runId, cancellationToken);
            if (current is null || current.Status == IngestionRunStatus.Cancelled)
            {
                await LogAsync("Run was cancelled; proposal discarded.");
                return;
            }

            await LogAsync("Validating the structured proposal…");
            var validated = IngestionProposalValidator.Validate(finalContent);
            var duplicateIds = await DetectDuplicatesAsync(validated, cancellationToken);
            var now = timeProvider.GetUtcNow();
            foreach (var item in validated)
            {
                Guid? duplicateOf = item.DuplicateOfId;
                var search = item.DuplicateOfId is null ? GetDuplicateSearch(item) : null;
                if (duplicateOf is null && search is not null &&
                    duplicateIds.TryGetValue((search.EntityType, search.Name), out var foundId))
                {
                    duplicateOf = foundId;
                }

                store.AddItem(IngestionProposalItem.Create(
                    runId, item.ClientRef, item.Kind, item.Summary, item.PayloadJson,
                    item.SourceTitle, item.SourceUrl, item.SourceAccessedDate,
                    item.Confidence, duplicateOf, item.Conflict, now));
            }
            run.MarkCompleted(now);
            store.AddEvent(IngestionRunEvent.Create(runId, sequence++,
                $"Proposal ready: {validated.Count} item(s) awaiting review. " +
                "Uncheck anything unwanted, then Save or Cancel.", now));
            await store.SaveAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            try
            {
                var failed = await store.FindRunAsync(runId, CancellationToken.None);
                if (failed is not null &&
                    failed.Status is IngestionRunStatus.Pending or IngestionRunStatus.Running)
                {
                    failed.MarkFailed(ex.Message, timeProvider.GetUtcNow());
                    store.AddEvent(IngestionRunEvent.Create(runId, sequence++,
                        $"Failed: {ex.Message}", timeProvider.GetUtcNow()));
                    await store.SaveAsync(CancellationToken.None);
                }
            }
            catch
            {
                // Best effort: the original failure is already the outcome.
            }
        }
    }

    private async Task<IReadOnlyDictionary<(string EntityType, string SearchTerm), Guid>>
        DetectDuplicatesAsync(
            IReadOnlyList<ValidatedProposalItem> items,
            CancellationToken cancellationToken)
    {
        var duplicateIds = new Dictionary<(string EntityType, string SearchTerm), Guid>();
        var searches = items
            .Where(item => item.DuplicateOfId is null)
            .Select(GetDuplicateSearch)
            .Where(search => search is not null)
            .Select(search => search!)
            .GroupBy(search => search.EntityType);

        foreach (var group in searches)
        {
            // SearchCatalogAsync trims but otherwise preserves the original term.
            // Keep raw variants separate because database Contains is case-sensitive
            // and can be collation-sensitive; normalize only for exact-match checks.
            var terms = group.Select(search => search.Name)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            if (terms.Length == 0) continue;

            var candidates = await store.SearchCatalogBatchAsync(
                group.Key, terms, cancellationToken);
            foreach (var term in terms)
            {
                var normalized = NameNormalization.Normalize(term);
                var match = candidates
                    .Where(candidate => string.Equals(
                        candidate.SearchTerm, term, StringComparison.Ordinal))
                    .Select(candidate => candidate.Match)
                    .FirstOrDefault(candidate =>
                        NameNormalization.Normalize(candidate.Name) == normalized);
                if (match is not null)
                    duplicateIds[(group.Key, term)] = match.Id;
            }
        }

        return duplicateIds;
    }

    private static DuplicateSearch? GetDuplicateSearch(ValidatedProposalItem item)
    {
        var (entityType, name) = item.Kind switch
        {
            IngestionItemKind.Person => ("person",
                IngestionProposalValidator.OptionalString(item.Payload, "birthName") ??
                IngestionProposalValidator.OptionalString(item.Payload, "name")),
            IngestionItemKind.Title => ("title",
                IngestionProposalValidator.OptionalString(item.Payload, "name")),
            IngestionItemKind.Song => ("song",
                IngestionProposalValidator.OptionalString(item.Payload, "name")),
            _ => (null, null),
        };

        return entityType is null || string.IsNullOrWhiteSpace(name)
            ? null
            : new DuplicateSearch(entityType, name.Trim());
    }

    private sealed record DuplicateSearch(string EntityType, string Name);

    private async Task<string> ExecuteToolAsync(
        JsonObject call, Func<string, Task> log, CancellationToken cancellationToken)
    {
        var function = call["function"] as JsonObject;
        var name = function?["name"]?.GetValue<string>() ?? "";
        JsonObject arguments;
        try
        {
            arguments = JsonNode.Parse(
                function?["arguments"]?.GetValue<string>() ?? "{}") as JsonObject ?? [];
        }
        catch (JsonException)
        {
            return JsonSerializer.Serialize(new { error = "Tool arguments were not valid JSON." });
        }

        try
        {
            switch (name)
            {
                case "catalog_search":
                {
                    var entityType = IngestionProposalValidator.OptionalString(arguments, "entityType") ?? "";
                    var term = IngestionProposalValidator.OptionalString(arguments, "searchTerm") ?? "";
                    await log($"Searching catalog ({entityType}): \"{term}\"");
                    var matches = await store.SearchCatalogAsync(entityType, term, cancellationToken);
                    return JsonSerializer.Serialize(new
                    {
                        matches = matches.Select(m => new
                        { entityType = m.EntityType, id = m.Id, name = m.Name, status = m.Status }),
                    });
                }
                case "fetch_url":
                {
                    var url = IngestionProposalValidator.OptionalString(arguments, "url") ?? "";
                    await log($"Reading source: {url}");
                    var text = await webFetcher.FetchTextAsync(url, cancellationToken);
                    return JsonSerializer.Serialize(new { url, text });
                }
                default:
                    return JsonSerializer.Serialize(new
                    { error = $"Unknown tool '{name}'. Only catalog_search and fetch_url exist." });
            }
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            await log($"Tool {name} failed: {ex.Message}");
            return JsonSerializer.Serialize(new { error = ex.Message });
        }
    }

    private static JsonArray ToolDefinitions() =>
    [
        Tool("catalog_search",
            "Search the existing catalog for duplicate/link candidates. Read-only.",
            new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject
                {
                    ["entityType"] = new JsonObject
                    {
                        ["type"] = "string",
                        ["enum"] = new JsonArray("artist", "person", "title", "song"),
                    },
                    ["searchTerm"] = new JsonObject { ["type"] = "string" },
                },
                ["required"] = new JsonArray("entityType", "searchTerm"),
            }),
        Tool("fetch_url",
            "Fetch a public http/https page as text to verify a cited source. Read-only.",
            new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject
                {
                    ["url"] = new JsonObject { ["type"] = "string" },
                },
                ["required"] = new JsonArray("url"),
            }),
    ];

    private static JsonObject Tool(string name, string description, JsonObject parameters) => new()
    {
        ["type"] = "function",
        ["function"] = new JsonObject
        {
            ["name"] = name,
            ["description"] = description,
            ["parameters"] = parameters,
        },
    };

    internal const string OutputContract = """
        ## Machine output contract (mandatory)

        Return ONLY one JSON object, no prose, shaped as:
        {"items":[{"clientRef":"unique-ref","kind":"artist_details|person|title|song|line_up|line_up_member|credit|evidence",
        "summary":"short human-readable line","payload":{...},
        "source":{"title":"...","url":"https://...","accessedDate":"yyyy-MM-dd"},
        "confidence":"high|medium|low","duplicateOfId":null,"conflict":null}]}

        Payload fields by kind:
        - artist_details: descriptive fields for the target record only
          (originCountryCode, originCity, formedDate, endedDate, biography;
          for a person target: birthDate, birthPlace, deathDate, deathPlace,
          biography; title target: originalReleaseDate, description; song
          target: description). Dates are partial: "1970", "1970-02" or
          "1970-02-13".
        - person: birthName, optional birthDate/birthPlace/deathDate/deathPlace/biography.
        - title: name, titleTypeCode (album|ep|single|compilation|live_album|
          soundtrack|demo|box_set|other), optional originalReleaseDate/description.
        - song: name, optional description.
        - line_up: name, optional startDate/endDate.
        - line_up_member: lineUpRef (clientRef of a line_up item) or lineUpId,
          personRef (clientRef of a person item) or personId/personName,
          optional startDate/endDate, roleNames array (e.g. ["lead vocals","guitar"]).
        - credit: titleRef/titleId or songRef/songId, personRef/personId/personName,
          roleName, optional creditedAs/creditDetail.
        - evidence: targetRef (clientRef of a line_up_member or credit item),
          optional note/locator.
        Every item needs a source with an absolute http/https URL. Reference
        other proposed items by clientRef, never by invented ids.
        """;
}
