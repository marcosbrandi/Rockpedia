using System.Text.Json;
using Rockpedia.Application.Artists;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.Persons;

public sealed record AliasResult(
    Guid Id, Guid OwnerId, string Alias, string AliasType,
    PartialDateResult? ValidFrom, PartialDateResult? ValidTo, string? Note,
    int? DisplayOrder, bool HasChronologyWarning, bool IsAmbiguous,
    bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record AddPersonAliasCommand(
    ActorContext Actor, Guid PersonId, string Alias, string AliasType,
    PartialDateInput? ValidFrom, PartialDateInput? ValidTo, string? Note,
    int? DisplayOrder, bool OverrideCanonicalCollision = false);
public sealed record AddArtistAliasCommand(
    ActorContext Actor, Guid ArtistId, string Alias, string AliasType,
    PartialDateInput? ValidFrom, PartialDateInput? ValidTo, string? Note,
    int? DisplayOrder, bool OverrideCanonicalCollision = false);
public sealed record SoftDeletePersonAliasCommand(ActorContext Actor, Guid PersonAliasId);
public sealed record RestorePersonAliasCommand(ActorContext Actor, Guid PersonAliasId);
public sealed record SoftDeleteArtistAliasCommand(ActorContext Actor, Guid ArtistAliasId);
public sealed record RestoreArtistAliasCommand(ActorContext Actor, Guid ArtistAliasId);
public sealed record ListPersonAliasesQuery(ActorContext? Actor, Guid PersonId, bool IncludeDeleted = false);
public sealed record ListArtistAliasesQuery(ActorContext? Actor, Guid ArtistId, bool IncludeDeleted = false);

public interface IAliasStore
{
    Task<PersonAlias?> FindPersonAliasByIdAsync(
        Guid aliasId, bool includeDeleted, CancellationToken cancellationToken);
    void AddPersonAlias(PersonAlias alias);
    Task<IReadOnlyList<PersonAlias>> ListPersonAliasesAsync(
        Guid personId, CancellationToken cancellationToken, bool includeDeleted = false);
    Task<int> CountLivePersonAliasesWithNormalizedAsync(
        string normalizedAlias, Guid excludePersonId,
        CancellationToken cancellationToken);
    Task<IReadOnlySet<string>> ListAmbiguousPersonAliasNamesAsync(
        IReadOnlyCollection<string> normalizedAliases, Guid excludePersonId,
        CancellationToken cancellationToken);
    Task<ArtistAlias?> FindArtistAliasByIdAsync(
        Guid aliasId, bool includeDeleted, CancellationToken cancellationToken);
    void AddArtistAlias(ArtistAlias alias);
    Task<IReadOnlyList<ArtistAlias>> ListArtistAliasesAsync(
        Guid artistId, CancellationToken cancellationToken, bool includeDeleted = false);
    Task<int> CountLiveArtistAliasesWithNormalizedAsync(
        string normalizedAlias, Guid excludeArtistId,
        CancellationToken cancellationToken);
    Task<IReadOnlySet<string>> ListAmbiguousArtistAliasNamesAsync(
        IReadOnlyCollection<string> normalizedAliases, Guid excludeArtistId,
        CancellationToken cancellationToken);

    /// <summary>Live canonical names for same-type collision checks (step 3.1).</summary>
    Task<IReadOnlyList<(Guid Id, string Name)>> ListLivePersonNamesAsync(
        CancellationToken cancellationToken);
    Task<IReadOnlyList<(Guid Id, string Name)>> ListLiveArtistNamesAsync(
        CancellationToken cancellationToken);
}

internal static class AliasSnapshot
{
    public static string Serialize(PersonAlias alias) => JsonSerializer.Serialize(new
    {
        id = alias.Id, personId = alias.PersonId, alias = alias.Alias,
        aliasType = alias.AliasType,
        validFrom = alias.ValidFrom?.Value,
        validFromPrecision = alias.ValidFrom?.PrecisionStorageValue,
        validTo = alias.ValidTo?.Value,
        validToPrecision = alias.ValidTo?.PrecisionStorageValue,
        note = alias.Note, displayOrder = alias.DisplayOrder,
        isDeleted = alias.IsDeleted,
        createdAt = alias.CreatedAt, updatedAt = alias.UpdatedAt,
    });

    public static string Serialize(ArtistAlias alias) => JsonSerializer.Serialize(new
    {
        id = alias.Id, artistId = alias.ArtistId, alias = alias.Alias,
        aliasType = alias.AliasType,
        validFrom = alias.ValidFrom?.Value,
        validFromPrecision = alias.ValidFrom?.PrecisionStorageValue,
        validTo = alias.ValidTo?.Value,
        validToPrecision = alias.ValidTo?.PrecisionStorageValue,
        note = alias.Note, displayOrder = alias.DisplayOrder,
        isDeleted = alias.IsDeleted,
        createdAt = alias.CreatedAt, updatedAt = alias.UpdatedAt,
    });
}

/// <summary>
/// Typed Person/Artist alias administration (step 3.1, Q7 normalization):
/// unique per owner, cross-owner collisions flagged ambiguous, and an
/// alias equal to another same-type canonical name allowed only with an
/// explicit Admin override and note. Aliases never merge identities.
/// </summary>
public sealed class AliasCommandHandlers(
    IAliasStore aliasStore,
    IPersonStore personStore,
    IArtistStore artistStore,
    ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<UseCaseResult<AliasResult>> HandleAsync(
        AddPersonAliasCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return Forbidden();
        }

        var person = await personStore.FindByIdAsync(
            command.PersonId, includeDeleted: false, cancellationToken);
        if (person is null)
        {
            return UseCaseResult<AliasResult>.NotFound("Person not found.");
        }

        PersonAlias alias;
        try
        {
            alias = PersonAlias.Create(
                command.PersonId, command.Alias,
                AliasTypeExtensions.ParsePersonAliasType(command.AliasType),
                command.ValidFrom?.ToPartialDate(), command.ValidTo?.ToPartialDate(),
                command.Note, command.DisplayOrder, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<AliasResult>.ValidationFailed(exception.Message);
        }

        var existing = await aliasStore.ListPersonAliasesAsync(
            command.PersonId, cancellationToken);
        if (existing.Any(other => other.NormalizedAlias == alias.NormalizedAlias))
        {
            return UseCaseResult<AliasResult>.Conflict(
                "This alias is already registered for the person.");
        }

        var canonicalNames = await aliasStore.ListLivePersonNamesAsync(cancellationToken);
        if (HasCanonicalCollision(canonicalNames, command.PersonId, alias.NormalizedAlias) &&
            (!command.OverrideCanonicalCollision ||
             string.IsNullOrWhiteSpace(command.Note)))
        {
            return CanonicalCollision();
        }

        var ambiguousCount = await aliasStore.CountLivePersonAliasesWithNormalizedAsync(
            alias.NormalizedAlias, command.PersonId, cancellationToken);
        aliasStore.AddPersonAlias(alias);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(PersonAlias),
            alias.Id, "create", beforeJson: null, AliasSnapshot.Serialize(alias),
            () => ToResult(alias, alias.PersonId, ambiguousCount > 0),
            cancellationToken);
    }

    public async Task<UseCaseResult<AliasResult>> HandleAsync(
        AddArtistAliasCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return Forbidden();
        }

        var artist = await artistStore.FindByIdAsync(
            command.ArtistId, includeDeleted: false, cancellationToken);
        if (artist is null)
        {
            return UseCaseResult<AliasResult>.NotFound("Artist not found.");
        }

        ArtistAlias alias;
        try
        {
            alias = ArtistAlias.Create(
                command.ArtistId, command.Alias,
                AliasTypeExtensions.ParseArtistAliasType(command.AliasType),
                command.ValidFrom?.ToPartialDate(), command.ValidTo?.ToPartialDate(),
                command.Note, command.DisplayOrder, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<AliasResult>.ValidationFailed(exception.Message);
        }

        var existing = await aliasStore.ListArtistAliasesAsync(
            command.ArtistId, cancellationToken);
        if (existing.Any(other => other.NormalizedAlias == alias.NormalizedAlias))
        {
            return UseCaseResult<AliasResult>.Conflict(
                "This alias is already registered for the artist.");
        }

        var canonicalNames = await aliasStore.ListLiveArtistNamesAsync(cancellationToken);
        if (HasCanonicalCollision(canonicalNames, command.ArtistId, alias.NormalizedAlias) &&
            (!command.OverrideCanonicalCollision ||
             string.IsNullOrWhiteSpace(command.Note)))
        {
            return CanonicalCollision();
        }

        var ambiguousCount = await aliasStore.CountLiveArtistAliasesWithNormalizedAsync(
            alias.NormalizedAlias, command.ArtistId, cancellationToken);
        aliasStore.AddArtistAlias(alias);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(ArtistAlias),
            alias.Id, "create", beforeJson: null, AliasSnapshot.Serialize(alias),
            () => ToResult(alias, alias.ArtistId, ambiguousCount > 0),
            cancellationToken);
    }

    public Task<UseCaseResult<AliasResult>> HandleAsync(
        SoftDeletePersonAliasCommand command, CancellationToken cancellationToken) =>
        ExecutePersonAliasAsync(command.Actor, command.PersonAliasId, "soft_delete",
            (alias, now) => alias.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<AliasResult>> HandleAsync(
        RestorePersonAliasCommand command, CancellationToken cancellationToken) =>
        ExecutePersonAliasAsync(command.Actor, command.PersonAliasId, "restore",
            (alias, now) => alias.Restore(now), cancellationToken);

    public Task<UseCaseResult<AliasResult>> HandleAsync(
        SoftDeleteArtistAliasCommand command, CancellationToken cancellationToken) =>
        ExecuteArtistAliasAsync(command.Actor, command.ArtistAliasId, "soft_delete",
            (alias, now) => alias.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<AliasResult>> HandleAsync(
        RestoreArtistAliasCommand command, CancellationToken cancellationToken) =>
        ExecuteArtistAliasAsync(command.Actor, command.ArtistAliasId, "restore",
            (alias, now) => alias.Restore(now), cancellationToken);

    internal static AliasResult ToResult(
        AliasBase alias, Guid ownerId, bool isAmbiguous) => new(
        alias.Id, ownerId, alias.Alias,
        alias switch
        {
            PersonAlias personAlias => personAlias.AliasType,
            ArtistAlias artistAlias => artistAlias.AliasType,
            _ => string.Empty,
        },
        PartialDateResult.From(alias.ValidFrom),
        PartialDateResult.From(alias.ValidTo), alias.Note, alias.DisplayOrder,
        alias.HasDefiniteChronologyWarning, isAmbiguous, alias.IsDeleted,
        alias.CreatedAt, alias.UpdatedAt);

    private static UseCaseResult<AliasResult> Forbidden() =>
        UseCaseResult<AliasResult>.Forbidden(
            "Only an Admin can change catalog records.");

    private static UseCaseResult<AliasResult> CanonicalCollision() =>
        UseCaseResult<AliasResult>.Conflict(
            "The alias matches another canonical name of the same type; " +
            "an explicit Admin override with a note is required.");

    private static bool HasCanonicalCollision(
        IReadOnlyList<(Guid Id, string Name)> canonicalNames,
        Guid ownerId,
        string normalizedAlias) =>
        canonicalNames.Any(entry =>
            entry.Id != ownerId &&
            NameNormalization.Normalize(entry.Name) == normalizedAlias);

    private async Task<UseCaseResult<AliasResult>> ExecutePersonAliasAsync(
        ActorContext actor, Guid aliasId, string operation,
        Action<PersonAlias, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(PersonAlias),
                aliasId, operation, "Forbidden: Admin required.", cancellationToken);
            return Forbidden();
        }

        var alias = await aliasStore.FindPersonAliasByIdAsync(
            aliasId, includeDeleted: true, cancellationToken);
        if (alias is null)
        {
            return UseCaseResult<AliasResult>.NotFound("Person alias not found.");
        }

        var beforeJson = AliasSnapshot.Serialize(alias);
        try
        {
            mutate(alias, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<AliasResult>.ValidationFailed(exception.Message);
        }

        var ambiguousCount = await aliasStore.CountLivePersonAliasesWithNormalizedAsync(
            alias.NormalizedAlias, alias.PersonId, cancellationToken);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(PersonAlias), alias.Id,
            operation, beforeJson, AliasSnapshot.Serialize(alias),
            () => ToResult(alias, alias.PersonId, ambiguousCount > 0),
            cancellationToken);
    }

    private async Task<UseCaseResult<AliasResult>> ExecuteArtistAliasAsync(
        ActorContext actor, Guid aliasId, string operation,
        Action<ArtistAlias, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(ArtistAlias),
                aliasId, operation, "Forbidden: Admin required.", cancellationToken);
            return Forbidden();
        }

        var alias = await aliasStore.FindArtistAliasByIdAsync(
            aliasId, includeDeleted: true, cancellationToken);
        if (alias is null)
        {
            return UseCaseResult<AliasResult>.NotFound("Artist alias not found.");
        }

        var beforeJson = AliasSnapshot.Serialize(alias);
        try
        {
            mutate(alias, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<AliasResult>.ValidationFailed(exception.Message);
        }

        var ambiguousCount = await aliasStore.CountLiveArtistAliasesWithNormalizedAsync(
            alias.NormalizedAlias, alias.ArtistId, cancellationToken);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(ArtistAlias), alias.Id,
            operation, beforeJson, AliasSnapshot.Serialize(alias),
            () => ToResult(alias, alias.ArtistId, ambiguousCount > 0),
            cancellationToken);
    }
}

public sealed class AliasQueryHandlers(
    IAliasStore aliasStore, IPersonStore personStore, IArtistStore artistStore)
{
    public async Task<UseCaseResult<IReadOnlyList<AliasResult>>> HandleAsync(
        ListPersonAliasesQuery query, CancellationToken cancellationToken)
    {
        var person = await personStore.FindByIdAsync(
            query.PersonId, includeDeleted: false, cancellationToken);
        if (person is null ||
            (query.Actor?.IsAdmin != true && person.Status != CatalogStatus.Published))
        {
            return UseCaseResult<IReadOnlyList<AliasResult>>.NotFound(
                "Person not found.");
        }

        var aliases = await aliasStore.ListPersonAliasesAsync(
            query.PersonId, cancellationToken,
            includeDeleted: query.IncludeDeleted && query.Actor?.IsAdmin == true);
        var ambiguousNames = aliases.Count == 0
            ? new HashSet<string>(StringComparer.Ordinal)
            : await aliasStore.ListAmbiguousPersonAliasNamesAsync(
                aliases.Select(alias => alias.NormalizedAlias).Distinct().ToArray(),
                query.PersonId, cancellationToken);
        var results = aliases
            .Select(alias => AliasCommandHandlers.ToResult(
                alias, alias.PersonId, ambiguousNames.Contains(alias.NormalizedAlias)))
            .ToList();

        return UseCaseResult<IReadOnlyList<AliasResult>>.Success(results);
    }

    public async Task<UseCaseResult<IReadOnlyList<AliasResult>>> HandleAsync(
        ListArtistAliasesQuery query, CancellationToken cancellationToken)
    {
        var artist = await artistStore.FindByIdAsync(
            query.ArtistId, includeDeleted: false, cancellationToken);
        if (artist is null ||
            (query.Actor?.IsAdmin != true && artist.Status != CatalogStatus.Published))
        {
            return UseCaseResult<IReadOnlyList<AliasResult>>.NotFound(
                "Artist not found.");
        }

        var aliases = await aliasStore.ListArtistAliasesAsync(
            query.ArtistId, cancellationToken,
            includeDeleted: query.IncludeDeleted && query.Actor?.IsAdmin == true);
        var ambiguousNames = aliases.Count == 0
            ? new HashSet<string>(StringComparer.Ordinal)
            : await aliasStore.ListAmbiguousArtistAliasNamesAsync(
                aliases.Select(alias => alias.NormalizedAlias).Distinct().ToArray(),
                query.ArtistId, cancellationToken);
        var results = aliases
            .Select(alias => AliasCommandHandlers.ToResult(
                alias, alias.ArtistId, ambiguousNames.Contains(alias.NormalizedAlias)))
            .ToList();

        return UseCaseResult<IReadOnlyList<AliasResult>>.Success(results);
    }
}
