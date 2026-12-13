using System.Reflection;
using System.Text.Json;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Ingestion;

namespace Rockpedia.Application.Agents;

public sealed record AgentDefinitionResult(
    Guid Id, string Key, string Name, string Target, bool IsActive,
    int CurrentVersion, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static AgentDefinitionResult From(AgentDefinition definition) => new(
        definition.Id, definition.Key, definition.Name,
        definition.Target.ToStorageValue(), definition.IsActive,
        definition.CurrentVersion, definition.CreatedAt, definition.UpdatedAt);
}

public sealed record AgentDefinitionVersionResult(
    Guid Id, int VersionNumber, string MarkdownContent, string ContentHash,
    string CreatedBy, string? ChangeNote, DateTimeOffset CreatedAt)
{
    public static AgentDefinitionVersionResult From(
        AgentDefinitionVersion version) => new(
        version.Id, version.VersionNumber, version.MarkdownContent,
        version.ContentHash, version.CreatedBy, version.ChangeNote,
        version.CreatedAt);
}

/// <summary>Version history entry without the Markdown body.</summary>
public sealed record AgentDefinitionVersionSummaryResult(
    Guid Id, int VersionNumber, string ContentHash, int ContentLength,
    string CreatedBy, string? ChangeNote, DateTimeOffset CreatedAt)
{
    public static AgentDefinitionVersionSummaryResult From(
        AgentDefinitionVersion version) => new(
        version.Id, version.VersionNumber, version.ContentHash,
        version.MarkdownContent.Length, version.CreatedBy, version.ChangeNote,
        version.CreatedAt);
}

public sealed record AgentDefinitionDetailResult(
    AgentDefinitionResult Definition,
    AgentDefinitionVersionResult Current,
    IReadOnlyList<AgentDefinitionVersionSummaryResult> History);

public sealed record ListAgentDefinitionsQuery(ActorContext Actor);
public sealed record GetAgentDefinitionQuery(ActorContext Actor, string Key);
public sealed record GetAgentDefinitionVersionQuery(
    ActorContext Actor, string Key, int VersionNumber);
public sealed record SaveAgentDefinitionVersionCommand(
    ActorContext Actor, string Key, int ExpectedVersion,
    string MarkdownContent, string? ChangeNote);
public sealed record ActivateAgentDefinitionCommand(ActorContext Actor, string Key);
public sealed record DeactivateAgentDefinitionCommand(ActorContext Actor, string Key);

/// <summary>One seeded agent definition, from the repo-versioned Markdown
/// files under <c>docs/ingestion/agents/</c>.</summary>
public sealed record AgentSeed(
    string Key, string Name, AgentTarget Target, string MarkdownContent);

public interface IAgentDefinitionStore
{
    /// <summary>Creates any missing seeded definitions with version 1.
    /// Idempotent: existing definitions and their refined versions are
    /// never touched.</summary>
    Task EnsureSeededAsync(
        IReadOnlyList<AgentSeed> seeds, DateTimeOffset now,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<AgentDefinition>> ListAsync(
        CancellationToken cancellationToken);

    Task<AgentDefinition?> FindByKeyAsync(
        string key, CancellationToken cancellationToken);

    Task<AgentDefinitionVersion?> FindVersionAsync(
        Guid agentDefinitionId, int versionNumber,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<AgentDefinitionVersion>> ListVersionsAsync(
        Guid agentDefinitionId, CancellationToken cancellationToken);

    void AddVersion(AgentDefinitionVersion version);
}

/// <summary>
/// Seed definitions embedded from <c>docs/ingestion/agents/*.md</c> at
/// build time, adapted from the RockCatalog POC criteria. The database
/// copy is the editable one; the repo files are the version-1 origin.
/// </summary>
public static class AgentSeedCatalog
{
    private static readonly (string Key, string Name, AgentTarget Target)[] Seeds =
    [
        ("artist-research", "Artist research", AgentTarget.Artist),
        ("person-research", "Person research", AgentTarget.Person),
        ("title-research", "Title research", AgentTarget.Title),
        ("song-research", "Song research", AgentTarget.Song),
    ];

    public static IReadOnlyList<AgentSeed> Load()
    {
        var assembly = typeof(AgentSeedCatalog).Assembly;
        return Seeds.Select(seed => new AgentSeed(
            seed.Key, seed.Name, seed.Target,
            ReadEmbedded(assembly, seed.Key))).ToList();
    }

    private static string ReadEmbedded(Assembly assembly, string key)
    {
        var resourceName = assembly.GetManifestResourceNames()
            .SingleOrDefault(name => name.EndsWith(
                $".{key}.md", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException(
                $"Embedded agent definition '{key}.md' was not found.");
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException(
                $"Embedded agent definition '{key}.md' could not be opened.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}

internal static class AgentDefinitionSnapshot
{
    public static string Serialize(
        AgentDefinition definition, AgentDefinitionVersion? version) =>
        JsonSerializer.Serialize(new
        {
            id = definition.Id,
            key = definition.Key,
            name = definition.Name,
            target = definition.Target.ToStorageValue(),
            isActive = definition.IsActive,
            currentVersion = definition.CurrentVersion,
            // Q9 redaction: definition content is audited by length and
            // hash only, never by body.
            contentLength = version?.MarkdownContent.Length,
            contentHash = version?.ContentHash,
            changeNote = version?.ChangeNote,
            createdAt = definition.CreatedAt,
            updatedAt = definition.UpdatedAt,
        });
}

/// <summary>
/// Agents tab use cases (owner design 2026-12-13): administrators list
/// the ingestion agents, open the Markdown definition, refine it and
/// save a new version; history is kept and executions will record the
/// version used. Admin-only; no agent execution in this slice.
/// </summary>
public sealed class AgentDefinitionHandlers(
    IAgentDefinitionStore store, ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private const string ForbiddenMessage =
        "Only an Admin can manage agent definitions.";

    public async Task<UseCaseResult<IReadOnlyList<AgentDefinitionResult>>>
        HandleAsync(
            ListAgentDefinitionsQuery query, CancellationToken cancellationToken)
    {
        if (!query.Actor.IsAdmin)
        {
            return UseCaseResult<IReadOnlyList<AgentDefinitionResult>>.Forbidden(
                ForbiddenMessage);
        }

        await EnsureSeededAsync(cancellationToken);
        var definitions = await store.ListAsync(cancellationToken);
        return UseCaseResult<IReadOnlyList<AgentDefinitionResult>>.Success(
            definitions.Select(AgentDefinitionResult.From).ToList());
    }

    public async Task<UseCaseResult<AgentDefinitionDetailResult>> HandleAsync(
        GetAgentDefinitionQuery query, CancellationToken cancellationToken)
    {
        if (!query.Actor.IsAdmin)
        {
            return UseCaseResult<AgentDefinitionDetailResult>.Forbidden(
                ForbiddenMessage);
        }

        await EnsureSeededAsync(cancellationToken);
        var definition = await store.FindByKeyAsync(query.Key, cancellationToken);
        if (definition is null)
        {
            return UseCaseResult<AgentDefinitionDetailResult>.NotFound(
                "Agent definition not found.");
        }

        var versions = await store.ListVersionsAsync(
            definition.Id, cancellationToken);
        var current = versions.SingleOrDefault(
            version => version.VersionNumber == definition.CurrentVersion);
        if (current is null)
        {
            return UseCaseResult<AgentDefinitionDetailResult>.NotFound(
                "Current agent definition version not found.");
        }

        return UseCaseResult<AgentDefinitionDetailResult>.Success(
            new AgentDefinitionDetailResult(
                AgentDefinitionResult.From(definition),
                AgentDefinitionVersionResult.From(current),
                versions
                    .OrderByDescending(version => version.VersionNumber)
                    .Select(AgentDefinitionVersionSummaryResult.From)
                    .ToList()));
    }

    public async Task<UseCaseResult<AgentDefinitionVersionResult>> HandleAsync(
        GetAgentDefinitionVersionQuery query, CancellationToken cancellationToken)
    {
        if (!query.Actor.IsAdmin)
        {
            return UseCaseResult<AgentDefinitionVersionResult>.Forbidden(
                ForbiddenMessage);
        }

        await EnsureSeededAsync(cancellationToken);
        var definition = await store.FindByKeyAsync(query.Key, cancellationToken);
        var version = definition is null
            ? null
            : await store.FindVersionAsync(
                definition.Id, query.VersionNumber, cancellationToken);
        return version is null
            ? UseCaseResult<AgentDefinitionVersionResult>.NotFound(
                "Agent definition version not found.")
            : UseCaseResult<AgentDefinitionVersionResult>.Success(
                AgentDefinitionVersionResult.From(version));
    }

    public async Task<UseCaseResult<AgentDefinitionDetailResult>> HandleAsync(
        SaveAgentDefinitionVersionCommand command,
        CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<AgentDefinitionDetailResult>.Forbidden(
                ForbiddenMessage);
        }

        await EnsureSeededAsync(cancellationToken);
        var definition = await store.FindByKeyAsync(command.Key, cancellationToken);
        if (definition is null)
        {
            return UseCaseResult<AgentDefinitionDetailResult>.NotFound(
                "Agent definition not found.");
        }

        var now = timeProvider.GetUtcNow();
        if (command.ExpectedVersion != definition.CurrentVersion)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, command.Actor, now, nameof(AgentDefinition),
                definition.Id, "save_version",
                $"Stale editor: expected version {command.ExpectedVersion}, " +
                $"current is {definition.CurrentVersion}.",
                cancellationToken);
            return UseCaseResult<AgentDefinitionDetailResult>.Conflict(
                $"The definition changed since it was opened (now at " +
                $"version {definition.CurrentVersion}). Reload before saving.");
        }

        var current = await store.FindVersionAsync(
            definition.Id, definition.CurrentVersion, cancellationToken);
        AgentDefinitionVersion version;
        try
        {
            version = AgentDefinitionVersion.Create(
                definition.Id, definition.CurrentVersion + 1,
                command.MarkdownContent, command.Actor.ActorId,
                command.ChangeNote, now);
        }
        catch (DomainException exception)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, command.Actor, now, nameof(AgentDefinition),
                definition.Id, "save_version", exception.Message,
                cancellationToken);
            return UseCaseResult<AgentDefinitionDetailResult>.ValidationFailed(
                exception.Message);
        }

        if (current is not null && current.ContentHash == version.ContentHash)
        {
            return UseCaseResult<AgentDefinitionDetailResult>.ValidationFailed(
                "The Markdown is unchanged; there is nothing to save.");
        }

        var history = await store.ListVersionsAsync(
            definition.Id, cancellationToken);
        var beforeJson = AgentDefinitionSnapshot.Serialize(definition, current);
        store.AddVersion(version);
        definition.AdvanceVersion(now);
        var afterJson = AgentDefinitionSnapshot.Serialize(definition, version);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(AgentDefinition),
            definition.Id, "save_version", beforeJson, afterJson,
            () => new AgentDefinitionDetailResult(
                AgentDefinitionResult.From(definition),
                AgentDefinitionVersionResult.From(version),
                history.Append(version)
                    .OrderByDescending(item => item.VersionNumber)
                    .Select(AgentDefinitionVersionSummaryResult.From)
                    .ToList()),
            cancellationToken);
    }

    public Task<UseCaseResult<AgentDefinitionResult>> HandleAsync(
        ActivateAgentDefinitionCommand command,
        CancellationToken cancellationToken) =>
        SetActiveAsync(command.Actor, command.Key, active: true, cancellationToken);

    public Task<UseCaseResult<AgentDefinitionResult>> HandleAsync(
        DeactivateAgentDefinitionCommand command,
        CancellationToken cancellationToken) =>
        SetActiveAsync(command.Actor, command.Key, active: false, cancellationToken);

    private async Task<UseCaseResult<AgentDefinitionResult>> SetActiveAsync(
        ActorContext actor, string key, bool active,
        CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            return UseCaseResult<AgentDefinitionResult>.Forbidden(ForbiddenMessage);
        }

        await EnsureSeededAsync(cancellationToken);
        var definition = await store.FindByKeyAsync(key, cancellationToken);
        if (definition is null)
        {
            return UseCaseResult<AgentDefinitionResult>.NotFound(
                "Agent definition not found.");
        }

        var now = timeProvider.GetUtcNow();
        var current = await store.FindVersionAsync(
            definition.Id, definition.CurrentVersion, cancellationToken);
        var beforeJson = AgentDefinitionSnapshot.Serialize(definition, current);
        if (active)
        {
            definition.Activate(now);
        }
        else
        {
            definition.Deactivate(now);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, now, nameof(AgentDefinition), definition.Id,
            active ? "activate" : "deactivate", beforeJson,
            AgentDefinitionSnapshot.Serialize(definition, current),
            () => AgentDefinitionResult.From(definition), cancellationToken);
    }

    private Task EnsureSeededAsync(CancellationToken cancellationToken) =>
        store.EnsureSeededAsync(
            AgentSeedCatalog.Load(), timeProvider.GetUtcNow(), cancellationToken);
}
