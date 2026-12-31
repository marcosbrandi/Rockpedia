using Rockpedia.Application.Common;
using Rockpedia.Application.Persons;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.PersonCatalog;

public sealed record PersonDiscographyItem(
    Guid Id, string Name, Guid TitleTypeId, PartialDateResult? OriginalReleaseDate, string Status);

public sealed record PersonSongbookRole(Guid RoleId, string RoleName, string? CreditedAs, string? CreditDetail, int? DisplayOrder);

public sealed record PersonSongbookTitleAppearance(Guid Id, string Name, string Status, Guid ArtistId);

public sealed record PersonSongbookItem(
    Guid Id, string Name, string Status,
    IReadOnlyList<PersonSongbookRole> Roles,
    IReadOnlyList<PersonSongbookTitleAppearance> AppearsOn);

public sealed record PersonArtistItem(
    Guid ArtistId, string ArtistName, string ArtistStatus,
    string Relationship, Guid? LineUpId, string? LineUpName);

public sealed record PersonDiscographyResult(IReadOnlyList<PersonDiscographyItem> Items, int Page, int PageSize, int TotalCount);
public sealed record PersonSongbookResult(IReadOnlyList<PersonSongbookItem> Items, int Page, int PageSize, int TotalCount);
public sealed record PersonArtistsResult(IReadOnlyList<PersonArtistItem> Items);

public sealed record GetPersonDiscographyQuery(ActorContext? Actor, Guid PersonId, int Page, int PageSize);
public sealed record GetPersonSongbookQuery(ActorContext? Actor, Guid PersonId, int Page, int PageSize);
public sealed record GetPersonArtistsQuery(ActorContext? Actor, Guid PersonId);

public interface IPersonCatalogReadStore
{
    Task<(IReadOnlyList<PersonDiscographyItem> Items, int TotalCount)> GetDiscographyAsync(
        Guid personId, bool includeUnpublished, int page, int pageSize, CancellationToken cancellationToken);
    Task<(IReadOnlyList<PersonSongbookItem> Items, int TotalCount)> GetSongbookAsync(
        Guid personId, bool includeUnpublished, int page, int pageSize, CancellationToken cancellationToken);
    Task<IReadOnlyList<PersonArtistItem>> GetArtistsAsync(
        Guid personId, bool includeUnpublished, CancellationToken cancellationToken);
}

public sealed class PersonCatalogQueryHandlers(IPersonStore personStore, IPersonCatalogReadStore readStore)
{
    public const int MaxPageSize = 100;

    public async Task<UseCaseResult<PersonDiscographyResult>> HandleAsync(
        GetPersonDiscographyQuery query, CancellationToken cancellationToken)
    {
        if (!CatalogUseCaseSupport.IsValidPage(query.Page, query.PageSize))
            return UseCaseResult<PersonDiscographyResult>.ValidationFailed(
                $"Page must be at least 1 and page size between 1 and {MaxPageSize}.");

        var includeUnpublished = query.Actor?.IsAdmin == true;
        var person = await personStore.FindByIdAsync(query.PersonId, includeDeleted: true, cancellationToken);
        if (!IsVisible(person, includeUnpublished))
            return UseCaseResult<PersonDiscographyResult>.NotFound("Person not found.");

        var (items, total) = await readStore.GetDiscographyAsync(
            query.PersonId, includeUnpublished, query.Page, query.PageSize, cancellationToken);
        return UseCaseResult<PersonDiscographyResult>.Success(
            new PersonDiscographyResult(items, query.Page, query.PageSize, total));
    }

    public async Task<UseCaseResult<PersonSongbookResult>> HandleAsync(
        GetPersonSongbookQuery query, CancellationToken cancellationToken)
    {
        if (!CatalogUseCaseSupport.IsValidPage(query.Page, query.PageSize))
            return UseCaseResult<PersonSongbookResult>.ValidationFailed(
                $"Page must be at least 1 and page size between 1 and {MaxPageSize}.");

        var includeUnpublished = query.Actor?.IsAdmin == true;
        var person = await personStore.FindByIdAsync(query.PersonId, includeDeleted: true, cancellationToken);
        if (!IsVisible(person, includeUnpublished))
            return UseCaseResult<PersonSongbookResult>.NotFound("Person not found.");

        var (items, total) = await readStore.GetSongbookAsync(
            query.PersonId, includeUnpublished, query.Page, query.PageSize, cancellationToken);
        return UseCaseResult<PersonSongbookResult>.Success(
            new PersonSongbookResult(items, query.Page, query.PageSize, total));
    }

    public async Task<UseCaseResult<PersonArtistsResult>> HandleAsync(
        GetPersonArtistsQuery query, CancellationToken cancellationToken)
    {
        var includeUnpublished = query.Actor?.IsAdmin == true;
        var person = await personStore.FindByIdAsync(query.PersonId, includeDeleted: true, cancellationToken);
        if (!IsVisible(person, includeUnpublished))
            return UseCaseResult<PersonArtistsResult>.NotFound("Person not found.");

        var items = await readStore.GetArtistsAsync(
            query.PersonId, includeUnpublished, cancellationToken);
        return UseCaseResult<PersonArtistsResult>.Success(new PersonArtistsResult(items));
    }

    private static bool IsVisible(Person? person, bool includeUnpublished) =>
        person is not null && !person.IsDeleted && person.MergedIntoId is null &&
        (includeUnpublished || person.Status == CatalogStatus.Published);
}
