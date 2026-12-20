using System.Text.Json;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.CatalogReferences;

public sealed record CatalogReferenceResult(
    Guid Id, Guid SourceId, string SourceTitle, string SourceType,
    string? SourceAuthorOrPublisher, int? SourceYear, string? SourceUrl, bool SourceIsActive,
    string TargetType, Guid TargetId, string? Note, string? Locator,
    bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static CatalogReferenceResult From(CatalogReference reference, Source source) => new(
        reference.Id, source.Id, source.Title, source.Type.ToStorageValue(),
        source.AuthorOrPublisher, source.Year, source.Url, source.IsActive, reference.TargetType,
        reference.TargetId, reference.Note, reference.Locator, reference.IsDeleted,
        reference.CreatedAt, reference.UpdatedAt);
}

public sealed record CatalogReferenceRow(CatalogReference Reference, Source Source);
public sealed record CreateCatalogReferenceCommand(
    ActorContext Actor, Guid SourceId, string TargetType, Guid TargetId,
    string? Note, string? Locator);
public sealed record UpdateCatalogReferenceCommand(
    ActorContext Actor, Guid ReferenceId, string? Note, string? Locator);
public sealed record DeleteCatalogReferenceCommand(ActorContext Actor, Guid ReferenceId);
public sealed record RestoreCatalogReferenceCommand(ActorContext Actor, Guid ReferenceId);
public sealed record ListCatalogReferencesQuery(
    ActorContext? Actor, string TargetType, Guid TargetId, bool IncludeDeleted = false);

public interface ICatalogReferenceStore
{
    Task<CatalogReferenceRow?> FindAsync(Guid id, bool includeDeleted, CancellationToken ct);
    Task<CatalogReferenceRow?> FindBySourceAndTargetAsync(
        Guid sourceId, string targetType, Guid targetId, bool includeDeleted, CancellationToken ct);
    void Add(CatalogReference reference);
    Task<IReadOnlyList<CatalogReferenceRow>> ListByTargetAsync(
        string targetType, Guid targetId, bool includeDeleted, bool isAdmin, CancellationToken ct);
    Task<bool> TargetIsVisibleAsync(string targetType, Guid targetId, bool isAdmin, CancellationToken ct);
    Task<Source?> FindSourceAsync(Guid sourceId, CancellationToken ct);
}

internal static class CatalogReferenceSnapshot
{
    public static string Serialize(CatalogReference item) => JsonSerializer.Serialize(new
    {
        id = item.Id, sourceId = item.SourceId, targetType = item.TargetType,
        targetId = item.TargetId, note = item.Note, locator = item.Locator,
        isDeleted = item.IsDeleted, createdAt = item.CreatedAt, updatedAt = item.UpdatedAt
    });
}

public sealed class CatalogReferenceCommandHandlers(
    ICatalogReferenceStore store, ICatalogUnitOfWork unitOfWork, TimeProvider timeProvider)
{
    public async Task<UseCaseResult<CatalogReferenceResult>> HandleAsync(
        CreateCatalogReferenceCommand command, CancellationToken ct)
    {
        if (!command.Actor.IsAdmin)
            return UseCaseResult<CatalogReferenceResult>.Forbidden("Only an Admin can manage catalog references.");

        var source = await store.FindSourceAsync(command.SourceId, ct);
        if (source is null || !source.IsActive)
            return UseCaseResult<CatalogReferenceResult>.ValidationFailed("Choose an active source.");

        if (!await store.TargetIsVisibleAsync(command.TargetType, command.TargetId, true, ct))
            return UseCaseResult<CatalogReferenceResult>.NotFound("Catalog target not found.");

        var existing = await store.FindBySourceAndTargetAsync(
            command.SourceId, command.TargetType, command.TargetId, true, ct);
        if (existing is not null)
        {
            if (!existing.Reference.IsDeleted)
                return UseCaseResult<CatalogReferenceResult>.Conflict("This source is already linked to the catalog item.");
            var before = CatalogReferenceSnapshot.Serialize(existing.Reference);
            existing.Reference.Restore(timeProvider.GetUtcNow());
            return await CatalogUseCaseSupport.CommitAsync(
                unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(CatalogReference),
                existing.Reference.Id, "restore_and_reuse", before,
                CatalogReferenceSnapshot.Serialize(existing.Reference),
                () => CatalogReferenceResult.From(existing.Reference, existing.Source), ct);
        }

        CatalogReference reference;
        try { reference = CatalogReference.Create(command.SourceId, command.TargetType, command.TargetId,
            command.Note, command.Locator, timeProvider.GetUtcNow()); }
        catch (DomainException ex) { return UseCaseResult<CatalogReferenceResult>.ValidationFailed(ex.Message); }

        store.Add(reference);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(CatalogReference),
            reference.Id, "create", null, CatalogReferenceSnapshot.Serialize(reference),
            () => CatalogReferenceResult.From(reference, source), ct);
    }

    public Task<UseCaseResult<CatalogReferenceResult>> HandleAsync(
        UpdateCatalogReferenceCommand command, CancellationToken ct) =>
        MutateAsync(command.Actor, command.ReferenceId, "update",
            (item, now) => item.Update(command.Note, command.Locator, now), ct);

    public Task<UseCaseResult<CatalogReferenceResult>> HandleAsync(
        DeleteCatalogReferenceCommand command, CancellationToken ct) =>
        MutateAsync(command.Actor, command.ReferenceId, "soft_delete",
            (item, now) => item.SoftDelete(now), ct);

    public Task<UseCaseResult<CatalogReferenceResult>> HandleAsync(
        RestoreCatalogReferenceCommand command, CancellationToken ct) =>
        MutateAsync(command.Actor, command.ReferenceId, "restore",
            (item, now) => item.Restore(now), ct);

    private async Task<UseCaseResult<CatalogReferenceResult>> MutateAsync(
        ActorContext actor, Guid id, string operation,
        Action<CatalogReference, DateTimeOffset> mutate, CancellationToken ct)
    {
        if (!actor.IsAdmin)
            return UseCaseResult<CatalogReferenceResult>.Forbidden("Only an Admin can manage catalog references.");
        var row = await store.FindAsync(id, true, ct);
        if (row is null) return UseCaseResult<CatalogReferenceResult>.NotFound("Catalog reference not found.");
        if (operation == "restore")
        {
            if (row.Source.IsDeleted || !row.Source.IsActive)
                return UseCaseResult<CatalogReferenceResult>.Conflict("Restore and activate the source before restoring this reference.");
            if (!await store.TargetIsVisibleAsync(row.Reference.TargetType, row.Reference.TargetId, true, ct))
                return UseCaseResult<CatalogReferenceResult>.Conflict("Restore the referenced catalog item first.");
            var duplicate = await store.FindBySourceAndTargetAsync(
                row.Reference.SourceId, row.Reference.TargetType, row.Reference.TargetId, false, ct);
            if (duplicate is not null && duplicate.Reference.Id != id)
                return UseCaseResult<CatalogReferenceResult>.Conflict("An active reference already exists for this source and item.");
        }
        var before = CatalogReferenceSnapshot.Serialize(row.Reference);
        try { mutate(row.Reference, timeProvider.GetUtcNow()); }
        catch (DomainException ex) { return UseCaseResult<CatalogReferenceResult>.ValidationFailed(ex.Message); }
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(CatalogReference), id,
            operation, before, CatalogReferenceSnapshot.Serialize(row.Reference),
            () => CatalogReferenceResult.From(row.Reference, row.Source), ct);
    }
}

public sealed class CatalogReferenceQueryHandlers(ICatalogReferenceStore store)
{
    public async Task<UseCaseResult<IReadOnlyList<CatalogReferenceResult>>> HandleAsync(
        ListCatalogReferencesQuery query, CancellationToken ct)
    {
        if (!await store.TargetIsVisibleAsync(query.TargetType, query.TargetId,
                query.Actor?.IsAdmin == true, ct))
            return UseCaseResult<IReadOnlyList<CatalogReferenceResult>>.NotFound("Catalog item not found.");
        var rows = await store.ListByTargetAsync(query.TargetType, query.TargetId,
            query.Actor?.IsAdmin == true && query.IncludeDeleted,
            query.Actor?.IsAdmin == true, ct);
        return UseCaseResult<IReadOnlyList<CatalogReferenceResult>>.Success(
            rows.Select(x => CatalogReferenceResult.From(x.Reference, x.Source)).ToList());
    }
}
