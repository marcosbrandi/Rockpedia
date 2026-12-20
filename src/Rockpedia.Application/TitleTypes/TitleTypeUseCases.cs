using System.Text.Json;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.TitleTypes;

public sealed record TitleTypeResult(
    Guid Id, string Code, string Name, bool IsActive,
    bool IsCollectionEligible, bool IsRatingEligible, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static TitleTypeResult From(TitleType titleType) => new(
        titleType.Id, titleType.Code, titleType.Name, titleType.IsActive,
        titleType.IsCollectionEligible, titleType.IsRatingEligible, titleType.IsDeleted,
        titleType.CreatedAt, titleType.UpdatedAt);
}

public sealed record CreateTitleTypeCommand(ActorContext Actor, string Code, string Name);
public sealed record RenameTitleTypeCommand(ActorContext Actor, Guid TitleTypeId, string Name);
public sealed record SetTitleTypeEligibilityCommand(
    ActorContext Actor, Guid TitleTypeId, bool IsCollectionEligible, bool IsRatingEligible);
public sealed record ActivateTitleTypeCommand(ActorContext Actor, Guid TitleTypeId);
public sealed record DeactivateTitleTypeCommand(ActorContext Actor, Guid TitleTypeId);
public sealed record SoftDeleteTitleTypeCommand(ActorContext Actor, Guid TitleTypeId);
public sealed record RestoreTitleTypeCommand(ActorContext Actor, Guid TitleTypeId);
public sealed record ListTitleTypesQuery(ActorContext? Actor, bool IncludeDeleted = false);

public interface ITitleTypeStore
{
    Task<TitleType?> FindByIdAsync(
        Guid titleTypeId, bool includeDeleted, CancellationToken cancellationToken);
    void Add(TitleType titleType);
    Task<IReadOnlyList<TitleType>> ListAsync(
        bool includeInactive, CancellationToken cancellationToken, bool includeDeleted = false);
}

internal static class TitleTypeSnapshot
{
    public static string Serialize(TitleType titleType) => JsonSerializer.Serialize(new
    {
        id = titleType.Id, code = titleType.Code, name = titleType.Name,
        isActive = titleType.IsActive,
        isCollectionEligible = titleType.IsCollectionEligible,
        isRatingEligible = titleType.IsRatingEligible,
        isDeleted = titleType.IsDeleted,
        createdAt = titleType.CreatedAt, updatedAt = titleType.UpdatedAt,
    });
}

/// <summary>
/// TitleType administration. No lifecycle of its own (slice-2 answer 5);
/// new types default to not eligible for collection or rating.
/// </summary>
public sealed class TitleTypeCommandHandlers(
    ITitleTypeStore titleTypeStore, ICatalogUnitOfWork unitOfWork, TimeProvider timeProvider)
{
    public async Task<UseCaseResult<TitleTypeResult>> HandleAsync(
        CreateTitleTypeCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<TitleTypeResult>.Forbidden(
                "Only an Admin can administer catalog types.");
        }

        TitleType titleType;
        try
        {
            titleType = TitleType.Create(command.Code, command.Name, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<TitleTypeResult>.ValidationFailed(exception.Message);
        }

        titleTypeStore.Add(titleType);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(TitleType),
            titleType.Id, "create", beforeJson: null, TitleTypeSnapshot.Serialize(titleType),
            () => TitleTypeResult.From(titleType), cancellationToken);
    }

    public Task<UseCaseResult<TitleTypeResult>> HandleAsync(
        RenameTitleTypeCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.TitleTypeId, "rename",
            (titleType, now) => titleType.Rename(command.Name, now), cancellationToken);

    public Task<UseCaseResult<TitleTypeResult>> HandleAsync(
        SetTitleTypeEligibilityCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.TitleTypeId, "set_eligibility",
            (titleType, now) => titleType.SetEligibility(
                command.IsCollectionEligible, command.IsRatingEligible, now),
            cancellationToken);

    public Task<UseCaseResult<TitleTypeResult>> HandleAsync(
        ActivateTitleTypeCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.TitleTypeId, "activate",
            (titleType, now) => titleType.Activate(now), cancellationToken);

    public Task<UseCaseResult<TitleTypeResult>> HandleAsync(
        DeactivateTitleTypeCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.TitleTypeId, "deactivate",
            (titleType, now) => titleType.Deactivate(now), cancellationToken);

    public Task<UseCaseResult<TitleTypeResult>> HandleAsync(
        SoftDeleteTitleTypeCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.TitleTypeId, "soft_delete",
            (titleType, now) => titleType.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<TitleTypeResult>> HandleAsync(
        RestoreTitleTypeCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.TitleTypeId, "restore",
            (titleType, now) => titleType.Restore(now), cancellationToken);

    private async Task<UseCaseResult<TitleTypeResult>> ExecuteAsync(
        ActorContext actor, Guid titleTypeId, string operation,
        Action<TitleType, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(TitleType), titleTypeId,
                operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<TitleTypeResult>.Forbidden(
                "Only an Admin can administer catalog types.");
        }

        var titleType = await titleTypeStore.FindByIdAsync(
            titleTypeId, includeDeleted: true, cancellationToken);
        if (titleType is null)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(TitleType), titleTypeId,
                operation, "Title type not found.", cancellationToken);
            return UseCaseResult<TitleTypeResult>.NotFound("Title type not found.");
        }

        if (operation == "restore")
        {
            var conflict = (await titleTypeStore.ListAsync(
                    includeInactive: true, cancellationToken))
                .FirstOrDefault(item => item.Id != titleType.Id &&
                    string.Equals(item.Code, titleType.Code, StringComparison.OrdinalIgnoreCase));
            if (conflict is not null)
            {
                return UseCaseResult<TitleTypeResult>.Conflict(
                    "A live title type with the same code already exists.");
            }
        }

        var beforeJson = TitleTypeSnapshot.Serialize(titleType);
        try
        {
            mutate(titleType, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(TitleType), titleTypeId,
                operation, exception.Message, cancellationToken);
            return UseCaseResult<TitleTypeResult>.ValidationFailed(exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(TitleType), titleType.Id,
            operation, beforeJson, TitleTypeSnapshot.Serialize(titleType),
            () => TitleTypeResult.From(titleType), cancellationToken);
    }
}

public sealed class TitleTypeQueryHandlers(ITitleTypeStore titleTypeStore)
{
    /// <summary>Public listing shows active types only; Admin also sees inactive.</summary>
    public async Task<UseCaseResult<IReadOnlyList<TitleTypeResult>>> HandleAsync(
        ListTitleTypesQuery query, CancellationToken cancellationToken)
    {
        var items = await titleTypeStore.ListAsync(
            includeInactive: query.Actor?.IsAdmin == true, cancellationToken,
            includeDeleted: query.Actor?.IsAdmin == true && query.IncludeDeleted);
        return UseCaseResult<IReadOnlyList<TitleTypeResult>>.Success(
            items.Select(TitleTypeResult.From).ToList());
    }
}
