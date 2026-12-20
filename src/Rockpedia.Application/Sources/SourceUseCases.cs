using System.Text.Json;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.Sources;

public sealed record SourceResult(
    Guid Id, string Title, string Type, string? AuthorOrPublisher,
    int? Year, string? Url, bool IsActive, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static SourceResult From(Source source) => new(
        source.Id, source.Title, source.Type.ToStorageValue(),
        source.AuthorOrPublisher, source.Year, source.Url,
        source.IsActive, source.IsDeleted, source.CreatedAt, source.UpdatedAt);
}

/// <summary>Evidence with its source citation denormalized, so detail
/// pages render provenance without a second round trip.</summary>
public sealed record EvidenceResult(
    Guid Id, Guid SourceId, string SourceTitle, string SourceType,
    string? SourceAuthorOrPublisher, int? SourceYear, string? SourceUrl,
    bool SourceIsActive, string TargetType, Guid TargetId,
    string? Note, string? Locator, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static EvidenceResult From(Evidence evidence, Source source) => new(
        evidence.Id, source.Id, source.Title, source.Type.ToStorageValue(),
        source.AuthorOrPublisher, source.Year, source.Url, source.IsActive,
        evidence.TargetType.ToStorageValue(), evidence.TargetId,
        evidence.Note, evidence.Locator, evidence.IsDeleted,
        evidence.CreatedAt, evidence.UpdatedAt);
}

public sealed record CreateSourceCommand(
    ActorContext Actor, string Title, string Type,
    string? AuthorOrPublisher, int? Year, string? Url);
public sealed record UpdateSourceCommand(
    ActorContext Actor, Guid SourceId, string Title, string Type,
    string? AuthorOrPublisher, int? Year, string? Url);
public sealed record ActivateSourceCommand(ActorContext Actor, Guid SourceId);
public sealed record DeactivateSourceCommand(ActorContext Actor, Guid SourceId);
public sealed record SoftDeleteSourceCommand(ActorContext Actor, Guid SourceId);
public sealed record RestoreSourceCommand(ActorContext Actor, Guid SourceId);
public sealed record ListSourcesQuery(
    ActorContext? Actor, string? Search, bool IncludeDeleted = false);
public sealed record GetSourceQuery(ActorContext? Actor, Guid SourceId);

public sealed record AddEvidenceCommand(
    ActorContext Actor, Guid SourceId, string TargetType, Guid TargetId,
    string? Note, string? Locator);
public sealed record UpdateEvidenceCommand(
    ActorContext Actor, Guid EvidenceId, string? Note, string? Locator);
public sealed record SoftDeleteEvidenceCommand(ActorContext Actor, Guid EvidenceId);
public sealed record RestoreEvidenceCommand(ActorContext Actor, Guid EvidenceId);
public sealed record ListEvidenceByTargetQuery(
    ActorContext? Actor, string TargetType, Guid TargetId, bool IncludeDeleted = false);
public sealed record ListEvidenceBySourceQuery(
    ActorContext? Actor, Guid SourceId, bool IncludeDeleted = false);

/// <summary>Evidence joined with its source, as read from persistence.</summary>
public sealed record EvidenceRow(Evidence Evidence, Source Source);

public interface ISourceStore
{
    Task<Source?> FindSourceByIdAsync(
        Guid sourceId, bool includeDeleted, CancellationToken cancellationToken);
    void AddSource(Source source);
    Task<IReadOnlyList<Source>> ListSourcesAsync(
        bool includeInactive, string? search, CancellationToken cancellationToken,
        bool includeDeleted = false);

    Task<Evidence?> FindEvidenceByIdAsync(
        Guid evidenceId, bool includeDeleted, CancellationToken cancellationToken);
    void AddEvidence(Evidence evidence);
    Task<IReadOnlyList<EvidenceRow>> ListEvidenceByTargetAsync(
        EvidenceTargetType targetType, Guid targetId,
        bool includeInactiveSources, CancellationToken cancellationToken,
        bool includeDeleted = false);
    Task<IReadOnlyList<EvidenceRow>> ListEvidenceBySourceAsync(
        Guid sourceId, bool includeUnpublishedTargets,
        CancellationToken cancellationToken, bool includeDeleted = false);

    /// <summary>True when the fact exists and is not soft-deleted. For
    /// non-Admin reads the fact's parent record must also be Published,
    /// so evidence never leaks unpublished catalog content (P2-14).</summary>
    Task<bool> TargetIsVisibleAsync(
        EvidenceTargetType targetType, Guid targetId, bool isAdmin,
        CancellationToken cancellationToken);
}

internal static class SourceSnapshot
{
    public static string Serialize(Source source) => JsonSerializer.Serialize(new
    {
        id = source.Id, title = source.Title,
        type = source.Type.ToStorageValue(),
        authorOrPublisher = source.AuthorOrPublisher, year = source.Year,
        url = source.Url, isActive = source.IsActive,
        isDeleted = source.IsDeleted,
        createdAt = source.CreatedAt, updatedAt = source.UpdatedAt,
    });

    public static string Serialize(Evidence evidence) => JsonSerializer.Serialize(new
    {
        id = evidence.Id, sourceId = evidence.SourceId,
        targetType = evidence.TargetType.ToStorageValue(),
        targetId = evidence.TargetId,
        noteLength = evidence.Note?.Length, locator = evidence.Locator,
        isDeleted = evidence.IsDeleted,
        createdAt = evidence.CreatedAt, updatedAt = evidence.UpdatedAt,
    });
}

/// <summary>
/// Source administration and evidence linking (owner-approved design,
/// 2026-12-13). Writes are Admin-only and Q9-audited; evidence is
/// optional everywhere and never blocks a catalog fact.
/// </summary>
public sealed class SourceCommandHandlers(
    ISourceStore sourceStore, ICatalogUnitOfWork unitOfWork, TimeProvider timeProvider)
{
    public async Task<UseCaseResult<SourceResult>> HandleAsync(
        CreateSourceCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<SourceResult>.Forbidden(
                "Only an Admin can administer sources.");
        }

        Source source;
        try
        {
            source = Source.Create(
                command.Title, SourceTypeExtensions.ParseSourceType(command.Type),
                command.AuthorOrPublisher, command.Year, command.Url,
                timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<SourceResult>.ValidationFailed(exception.Message);
        }

        sourceStore.AddSource(source);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(Source),
            source.Id, "create", beforeJson: null, SourceSnapshot.Serialize(source),
            () => SourceResult.From(source), cancellationToken);
    }

    public Task<UseCaseResult<SourceResult>> HandleAsync(
        UpdateSourceCommand command, CancellationToken cancellationToken) =>
        ExecuteSourceAsync(command.Actor, command.SourceId, "update",
            (source, now) => source.Update(
                command.Title, SourceTypeExtensions.ParseSourceType(command.Type),
                command.AuthorOrPublisher, command.Year, command.Url, now),
            cancellationToken);

    public Task<UseCaseResult<SourceResult>> HandleAsync(
        ActivateSourceCommand command, CancellationToken cancellationToken) =>
        ExecuteSourceAsync(command.Actor, command.SourceId, "activate",
            (source, now) => source.Activate(now), cancellationToken);

    public Task<UseCaseResult<SourceResult>> HandleAsync(
        DeactivateSourceCommand command, CancellationToken cancellationToken) =>
        ExecuteSourceAsync(command.Actor, command.SourceId, "deactivate",
            (source, now) => source.Deactivate(now), cancellationToken);

    public Task<UseCaseResult<SourceResult>> HandleAsync(
        SoftDeleteSourceCommand command, CancellationToken cancellationToken) =>
        ExecuteSourceAsync(command.Actor, command.SourceId, "soft_delete",
            (source, now) => source.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<SourceResult>> HandleAsync(
        RestoreSourceCommand command, CancellationToken cancellationToken) =>
        ExecuteSourceAsync(command.Actor, command.SourceId, "restore",
            (source, now) => source.Restore(now), cancellationToken);

    public async Task<UseCaseResult<EvidenceResult>> HandleAsync(
        AddEvidenceCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<EvidenceResult>.Forbidden(
                "Only an Admin can manage evidence.");
        }

        EvidenceTargetType targetType;
        try
        {
            targetType = EvidenceTargetTypeExtensions.ParseEvidenceTargetType(
                command.TargetType);
        }
        catch (DomainException exception)
        {
            return UseCaseResult<EvidenceResult>.ValidationFailed(exception.Message);
        }

        var source = await sourceStore.FindSourceByIdAsync(
            command.SourceId, includeDeleted: false, cancellationToken);
        if (source is null)
        {
            return UseCaseResult<EvidenceResult>.NotFound("Source not found.");
        }

        if (!source.IsActive)
        {
            return UseCaseResult<EvidenceResult>.ValidationFailed(
                "Evidence cannot cite a deactivated source; reactivate it first.");
        }

        if (!await sourceStore.TargetIsVisibleAsync(
                targetType, command.TargetId, isAdmin: true, cancellationToken))
        {
            return UseCaseResult<EvidenceResult>.NotFound(
                "Evidence target not found.");
        }

        Evidence evidence;
        try
        {
            evidence = Evidence.Create(
                command.SourceId, targetType, command.TargetId,
                command.Note, command.Locator, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<EvidenceResult>.ValidationFailed(exception.Message);
        }

        sourceStore.AddEvidence(evidence);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(Evidence),
            evidence.Id, "create", beforeJson: null,
            SourceSnapshot.Serialize(evidence),
            () => EvidenceResult.From(evidence, source), cancellationToken);
    }

    public Task<UseCaseResult<EvidenceResult>> HandleAsync(
        UpdateEvidenceCommand command, CancellationToken cancellationToken) =>
        ExecuteEvidenceAsync(command.Actor, command.EvidenceId, "update",
            (evidence, now) => evidence.Update(command.Note, command.Locator, now),
            cancellationToken);

    public Task<UseCaseResult<EvidenceResult>> HandleAsync(
        SoftDeleteEvidenceCommand command, CancellationToken cancellationToken) =>
        ExecuteEvidenceAsync(command.Actor, command.EvidenceId, "soft_delete",
            (evidence, now) => evidence.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<EvidenceResult>> HandleAsync(
        RestoreEvidenceCommand command, CancellationToken cancellationToken) =>
        ExecuteEvidenceAsync(command.Actor, command.EvidenceId, "restore",
            (evidence, now) => evidence.Restore(now), cancellationToken);

    private async Task<UseCaseResult<SourceResult>> ExecuteSourceAsync(
        ActorContext actor, Guid sourceId, string operation,
        Action<Source, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Source), sourceId,
                operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<SourceResult>.Forbidden(
                "Only an Admin can administer sources.");
        }

        var source = await sourceStore.FindSourceByIdAsync(
            sourceId, includeDeleted: true, cancellationToken);
        if (source is null)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Source), sourceId,
                operation, "Source not found.", cancellationToken);
            return UseCaseResult<SourceResult>.NotFound("Source not found.");
        }

        var beforeJson = SourceSnapshot.Serialize(source);
        try
        {
            mutate(source, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Source), sourceId,
                operation, exception.Message, cancellationToken);
            return UseCaseResult<SourceResult>.ValidationFailed(exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Source), source.Id,
            operation, beforeJson, SourceSnapshot.Serialize(source),
            () => SourceResult.From(source), cancellationToken);
    }

    private async Task<UseCaseResult<EvidenceResult>> ExecuteEvidenceAsync(
        ActorContext actor, Guid evidenceId, string operation,
        Action<Evidence, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Evidence),
                evidenceId, operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<EvidenceResult>.Forbidden(
                "Only an Admin can manage evidence.");
        }

        var evidence = await sourceStore.FindEvidenceByIdAsync(
            evidenceId, includeDeleted: true, cancellationToken);
        if (evidence is null)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Evidence),
                evidenceId, operation, "Evidence not found.", cancellationToken);
            return UseCaseResult<EvidenceResult>.NotFound("Evidence not found.");
        }

        var source = await sourceStore.FindSourceByIdAsync(
            evidence.SourceId, includeDeleted: true, cancellationToken);
        if (source is null)
        {
            return UseCaseResult<EvidenceResult>.NotFound("Source not found.");
        }

        if (operation == "restore")
        {
            if (source.IsDeleted)
            {
                return UseCaseResult<EvidenceResult>.Conflict(
                    "Restore the source before restoring its evidence.");
            }

            if (!await sourceStore.TargetIsVisibleAsync(
                    evidence.TargetType, evidence.TargetId, isAdmin: true,
                    cancellationToken))
            {
                return UseCaseResult<EvidenceResult>.Conflict(
                    "Restore the referenced catalog fact before restoring this evidence.");
            }
        }

        var beforeJson = SourceSnapshot.Serialize(evidence);
        try
        {
            mutate(evidence, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Evidence),
                evidenceId, operation, exception.Message, cancellationToken);
            return UseCaseResult<EvidenceResult>.ValidationFailed(exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Evidence),
            evidence.Id, operation, beforeJson, SourceSnapshot.Serialize(evidence),
            () => EvidenceResult.From(evidence, source), cancellationToken);
    }
}

public sealed class SourceQueryHandlers(ISourceStore sourceStore)
{
    /// <summary>Public listing shows active sources only; Admin also sees
    /// deactivated ones.</summary>
    public async Task<UseCaseResult<IReadOnlyList<SourceResult>>> HandleAsync(
        ListSourcesQuery query, CancellationToken cancellationToken)
    {
        var items = await sourceStore.ListSourcesAsync(
            includeInactive: query.Actor?.IsAdmin == true, query.Search,
            cancellationToken,
            includeDeleted: query.Actor?.IsAdmin == true && query.IncludeDeleted);
        return UseCaseResult<IReadOnlyList<SourceResult>>.Success(
            items.Select(SourceResult.From).ToList());
    }

    public async Task<UseCaseResult<SourceResult>> HandleAsync(
        GetSourceQuery query, CancellationToken cancellationToken)
    {
        var source = await sourceStore.FindSourceByIdAsync(
            query.SourceId, includeDeleted: false, cancellationToken);
        if (source is null ||
            (!source.IsActive && query.Actor?.IsAdmin != true))
        {
            return UseCaseResult<SourceResult>.NotFound("Source not found.");
        }

        return UseCaseResult<SourceResult>.Success(SourceResult.From(source));
    }

    /// <summary>Evidence for one catalog fact. Public reads require the
    /// fact's parent record to be Published and the source to be active;
    /// Admin sees evidence for Draft/Archived facts and deactivated
    /// sources too.</summary>
    public async Task<UseCaseResult<IReadOnlyList<EvidenceResult>>> HandleAsync(
        ListEvidenceByTargetQuery query, CancellationToken cancellationToken)
    {
        EvidenceTargetType targetType;
        try
        {
            targetType = EvidenceTargetTypeExtensions.ParseEvidenceTargetType(
                query.TargetType);
        }
        catch (DomainException exception)
        {
            return UseCaseResult<IReadOnlyList<EvidenceResult>>.ValidationFailed(
                exception.Message);
        }

        var isAdmin = query.Actor?.IsAdmin == true;
        if (!await sourceStore.TargetIsVisibleAsync(
                targetType, query.TargetId, isAdmin, cancellationToken))
        {
            return UseCaseResult<IReadOnlyList<EvidenceResult>>.NotFound(
                "Evidence target not found.");
        }

        var rows = await sourceStore.ListEvidenceByTargetAsync(
            targetType, query.TargetId, includeInactiveSources: isAdmin,
            cancellationToken, includeDeleted: isAdmin && query.IncludeDeleted);
        return UseCaseResult<IReadOnlyList<EvidenceResult>>.Success(
            rows.Select(row => EvidenceResult.From(row.Evidence, row.Source))
                .ToList());
    }

    public async Task<UseCaseResult<IReadOnlyList<EvidenceResult>>> HandleAsync(
        ListEvidenceBySourceQuery query, CancellationToken cancellationToken)
    {
        var isAdmin = query.Actor?.IsAdmin == true;
        var source = await sourceStore.FindSourceByIdAsync(
            query.SourceId, includeDeleted: isAdmin && query.IncludeDeleted, cancellationToken);
        if (source is null || (!source.IsActive && !isAdmin))
        {
            return UseCaseResult<IReadOnlyList<EvidenceResult>>.NotFound(
                "Source not found.");
        }

        var rows = await sourceStore.ListEvidenceBySourceAsync(
            query.SourceId, includeUnpublishedTargets: isAdmin, cancellationToken,
            includeDeleted: isAdmin && query.IncludeDeleted);
        return UseCaseResult<IReadOnlyList<EvidenceResult>>.Success(
            rows.Select(row => EvidenceResult.From(row.Evidence, row.Source))
                .ToList());
    }
}
