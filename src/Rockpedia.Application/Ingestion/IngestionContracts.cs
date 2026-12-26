using System.Text.Json;
using System.Text.Json.Nodes;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Ingestion;

namespace Rockpedia.Application.Ingestion;

/// <summary>AI-Gateway (OpenAI-compatible) configuration. Values come from
/// host configuration/environment, never from the repository; missing
/// values fail closed.</summary>
public sealed record IngestionLlmOptions(string? BaseUrl, string? ApiKey, string? Model)
{
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(BaseUrl) &&
        !string.IsNullOrWhiteSpace(ApiKey) &&
        !string.IsNullOrWhiteSpace(Model);
    public const string NotConfiguredMessage =
        "Ingestion LLM is not configured. Set Ingestion:LlmBaseUrl, " +
        "Ingestion:LlmApiKey and Ingestion:LlmModel (AI-Gateway).";
}

public sealed record IngestionRunResult(
    Guid Id, string AgentKey, int AgentVersion, string TargetType, Guid TargetId,
    string TargetName, string Status, string Actor, string? Error,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? StartedAt, DateTimeOffset? CompletedAt)
{
    public static IngestionRunResult From(IngestionRun run) => new(
        run.Id, run.AgentKey, run.AgentVersion, run.TargetType.ToStorageValue(),
        run.TargetId, run.TargetName, run.Status.ToStorageValue(), run.Actor,
        run.Error, run.CreatedAt, run.UpdatedAt, run.StartedAt, run.CompletedAt);
}

public sealed record IngestionRunEventResult(
    Guid Id, int Sequence, string Message, DateTimeOffset CreatedAt)
{
    public static IngestionRunEventResult From(IngestionRunEvent e) =>
        new(e.Id, e.Sequence, e.Message, e.CreatedAt);
}

public sealed record IngestionProposalItemResult(
    Guid Id, string ClientRef, string Kind, string Summary, JsonElement Payload,
    string? SourceTitle, string? SourceUrl, DateOnly? SourceAccessedDate,
    string? Confidence, Guid? DuplicateOfId, string? Conflict, string Status,
    Guid? PromotedEntityId)
{
    public static IngestionProposalItemResult From(IngestionProposalItem item) => new(
        item.Id, item.ClientRef, item.Kind.ToStorageValue(), item.Summary,
        JsonDocument.Parse(item.PayloadJson).RootElement.Clone(),
        item.SourceTitle, item.SourceUrl, item.SourceAccessedDate, item.Confidence,
        item.DuplicateOfId, item.Conflict, item.Status.ToStorageValue(),
        item.PromotedEntityId);
}

public sealed record IngestionRunDetailResult(
    IngestionRunResult Run,
    IReadOnlyList<IngestionRunEventResult> Events,
    IReadOnlyList<IngestionProposalItemResult> Items);

public sealed record StartIngestionRunCommand(
    ActorContext Actor, string AgentKey, string TargetType, Guid TargetId, string TargetName);
public sealed record GetIngestionRunQuery(ActorContext Actor, Guid RunId);
public sealed record PromoteIngestionRunCommand(
    ActorContext Actor, Guid RunId, IReadOnlyList<Guid> SelectedItemIds);
public sealed record CancelIngestionRunCommand(ActorContext Actor, Guid RunId);

/// <summary>Read-only catalog match used by duplicate marking and the
/// agent's catalog_search tool.</summary>
public sealed record CatalogMatch(string EntityType, Guid Id, string Name, string? Status);

/// <summary>A catalog match associated with the exact search term that produced it.</summary>
public sealed record CatalogSearchCandidate(string SearchTerm, CatalogMatch Match);

/// <summary>
/// Persistence port for ingestion. Promotion adds catalog entities to the
/// same unit of work, so Save (Admin checkbox selection) is one
/// transaction with one Q9 audit entry linking the run.
/// </summary>
public interface IIngestionStore
{
    Task<IngestionRun?> FindRunAsync(Guid runId, CancellationToken cancellationToken);
    void AddRun(IngestionRun run);
    void AddEvent(IngestionRunEvent runEvent);
    void AddItem(IngestionProposalItem item);
    Task<IReadOnlyList<IngestionRunEvent>> ListEventsAsync(Guid runId, CancellationToken cancellationToken);
    Task<IReadOnlyList<IngestionProposalItem>> ListItemsAsync(Guid runId, CancellationToken cancellationToken);
    Task<int> NextEventSequenceAsync(Guid runId, CancellationToken cancellationToken);
    Task SaveAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<CatalogMatch>> SearchCatalogAsync(
        string entityType, string searchTerm, CancellationToken cancellationToken);
    Task<IReadOnlyList<CatalogSearchCandidate>> SearchCatalogBatchAsync(
        string entityType, IReadOnlyList<string> searchTerms, CancellationToken cancellationToken);
    Task<Artist?> FindArtistAsync(Guid id, CancellationToken cancellationToken);
    Task<Person?> FindPersonAsync(Guid id, CancellationToken cancellationToken);
    Task<Title?> FindTitleAsync(Guid id, CancellationToken cancellationToken);
    Task<Song?> FindSongAsync(Guid id, CancellationToken cancellationToken);
    Task<LineUp?> FindLineUpAsync(Guid id, CancellationToken cancellationToken);
    Task<TitleType?> FindTitleTypeByCodeAsync(string code, CancellationToken cancellationToken);
    Task<Role?> FindRoleAsync(string nameOrSlug, CancellationToken cancellationToken);
    Task<Source?> FindSourceByUrlAsync(string url, CancellationToken cancellationToken);
    Task<LineUp?> FindLineUpByArtistAndNameAsync(Guid artistId, string name, CancellationToken cancellationToken);
    Task<LineUpMember?> FindLineUpMemberAsync(Guid lineUpId, Guid personId, CancellationToken cancellationToken);
    Task<bool> MemberRoleExistsAsync(Guid memberId, Guid roleId, CancellationToken cancellationToken);
    Task<bool> TitleCreditExistsAsync(Guid titleId, Guid personId, Guid roleId, CancellationToken cancellationToken);
    Task<bool> SongCreditExistsAsync(Guid songId, Guid personId, Guid roleId, CancellationToken cancellationToken);
    void AddArtist(Artist artist);
    void AddPerson(Person person);
    void AddTitle(Title title);
    void AddSong(Song song);
    void AddLineUp(LineUp lineUp);
    void AddLineUpMember(LineUpMember member);
    void AddLineUpMemberRole(LineUpMemberRole memberRole);
    void AddTitleCredit(TitleCredit credit);
    void AddSongCredit(SongCredit credit);
    void AddSource(Source source);
    void AddEvidence(Evidence evidence);
}

/// <summary>One OpenAI-compatible chat-completions call. Returns the
/// assistant message object (content and/or tool_calls).</summary>
public interface IIngestionLlmClient
{
    Task<JsonObject> ChatAsync(JsonArray messages, JsonArray tools, CancellationToken cancellationToken);
}

/// <summary>Read-only web fetch for sources the agent names. Implementations
/// enforce http/https, timeout, size cap and SSRF guards.</summary>
public interface IIngestionWebFetcher
{
    Task<string> FetchTextAsync(string url, CancellationToken cancellationToken);
}

/// <summary>Background dispatch port; the Api host owns the queue/worker.</summary>
public interface IIngestionRunQueue
{
    void Enqueue(Guid runId);
}
