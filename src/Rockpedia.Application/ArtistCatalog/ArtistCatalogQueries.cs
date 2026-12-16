using Rockpedia.Application.Artists;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.ArtistCatalog;

public sealed record ArtistDiscographyItem(
    Guid Id,
    string Name,
    Guid TitleTypeId,
    PartialDateResult? OriginalReleaseDate,
    string Status)
{
    public static ArtistDiscographyItem From(Title title) => new(
        title.Id,
        title.Name,
        title.TitleTypeId,
        PartialDateResult.From(title.OriginalReleaseDate),
        title.Status.ToStorageValue());
}

public sealed record ArtistDiscographyResult(
    IReadOnlyList<ArtistDiscographyItem> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record ArtistSongbookTitleAppearance(
    Guid Id,
    string Name,
    string Status);

public sealed record ArtistSongbookItem(
    Guid Id,
    string Name,
    string Status,
    IReadOnlyList<ArtistSongbookTitleAppearance> AppearsOn);

public sealed record ArtistSongbookResult(
    IReadOnlyList<ArtistSongbookItem> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record GetArtistDiscographyQuery(
    ActorContext? Actor,
    Guid ArtistId,
    int Page,
    int PageSize);

public sealed record GetArtistSongbookQuery(
    ActorContext? Actor,
    Guid ArtistId,
    int Page,
    int PageSize);

/// <summary>
/// Read-only persistence port for Artist Discography and Songbook.
/// Both queries are projections over canonical catalog relationships;
/// neither view has a persisted entity.
/// </summary>
public interface IArtistCatalogReadStore
{
    Task<(IReadOnlyList<Title> Items, int TotalCount)> GetDiscographyAsync(
        Guid artistId,
        bool includeUnpublished,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<(IReadOnlyList<ArtistSongbookItem> Items, int TotalCount)> GetSongbookAsync(
        Guid artistId,
        bool includeUnpublished,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}

/// <summary>
/// Artist-specific read slices. Public users see only Published Artists,
/// Titles and Songs; Admins can inspect Draft and Archived catalog records.
/// </summary>
public sealed class ArtistCatalogQueryHandlers(
    IArtistStore artistStore,
    IArtistCatalogReadStore readStore)
{
    public const int MaxPageSize = 100;

    public async Task<UseCaseResult<ArtistDiscographyResult>> HandleAsync(
        GetArtistDiscographyQuery query,
        CancellationToken cancellationToken)
    {
        if (!CatalogUseCaseSupport.IsValidPage(query.Page, query.PageSize))
        {
            return UseCaseResult<ArtistDiscographyResult>.ValidationFailed(
                $"Page must be at least 1 and page size between 1 and {MaxPageSize}.");
        }

        var includeUnpublished = query.Actor?.IsAdmin == true;
        var artist = await artistStore.FindByIdAsync(
            query.ArtistId, includeDeleted: true, cancellationToken);
        if (!IsVisible(artist, includeUnpublished))
        {
            return UseCaseResult<ArtistDiscographyResult>.NotFound("Artist not found.");
        }

        var (items, totalCount) = await readStore.GetDiscographyAsync(
            query.ArtistId, includeUnpublished, query.Page, query.PageSize,
            cancellationToken);

        return UseCaseResult<ArtistDiscographyResult>.Success(
            new ArtistDiscographyResult(
                items.Select(ArtistDiscographyItem.From).ToList(),
                query.Page, query.PageSize, totalCount));
    }

    public async Task<UseCaseResult<ArtistSongbookResult>> HandleAsync(
        GetArtistSongbookQuery query,
        CancellationToken cancellationToken)
    {
        if (!CatalogUseCaseSupport.IsValidPage(query.Page, query.PageSize))
        {
            return UseCaseResult<ArtistSongbookResult>.ValidationFailed(
                $"Page must be at least 1 and page size between 1 and {MaxPageSize}.");
        }

        var includeUnpublished = query.Actor?.IsAdmin == true;
        var artist = await artistStore.FindByIdAsync(
            query.ArtistId, includeDeleted: true, cancellationToken);
        if (!IsVisible(artist, includeUnpublished))
        {
            return UseCaseResult<ArtistSongbookResult>.NotFound("Artist not found.");
        }

        var (items, totalCount) = await readStore.GetSongbookAsync(
            query.ArtistId, includeUnpublished, query.Page, query.PageSize,
            cancellationToken);

        return UseCaseResult<ArtistSongbookResult>.Success(
            new ArtistSongbookResult(items, query.Page, query.PageSize, totalCount));
    }

    private static bool IsVisible(Artist? artist, bool includeUnpublished) =>
        artist is not null &&
        !artist.IsDeleted &&
        artist.MergedIntoId is null &&
        (includeUnpublished || artist.Status == CatalogStatus.Published);
}
