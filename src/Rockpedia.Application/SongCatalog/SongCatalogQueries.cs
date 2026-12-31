using Rockpedia.Application.Common;
using Rockpedia.Application.Songs;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.SongCatalog;

public sealed record SongTitleItem(
    Guid Id,
    string Name,
    Guid ArtistId,
    string ArtistName,
    string ArtistStatus,
    int DefaultPosition,
    PartialDateResult? OriginalReleaseDate,
    string Status);

public sealed record SongTitlesResult(
    IReadOnlyList<SongTitleItem> Items, int Page, int PageSize, int TotalCount);

public sealed record GetSongTitlesQuery(
    ActorContext? Actor, Guid SongId, int Page, int PageSize);

/// <summary>
/// Read-only persistence port for the Song Titles tab: the Titles where
/// the Song appears, through TitleSong, in one bounded joined query.
/// </summary>
public interface ISongCatalogReadStore
{
    Task<(IReadOnlyList<SongTitleItem> Items, int TotalCount)> GetTitlesAsync(
        Guid songId, bool includeUnpublished, int page, int pageSize,
        CancellationToken cancellationToken);
}

/// <summary>
/// Song-specific read slice. Public users see only Published Songs,
/// Titles and Artists; Admins can inspect Draft and Archived records.
/// </summary>
public sealed class SongCatalogQueryHandlers(
    ISongStore songStore,
    ISongCatalogReadStore readStore)
{
    public const int MaxPageSize = 100;

    public async Task<UseCaseResult<SongTitlesResult>> HandleAsync(
        GetSongTitlesQuery query,
        CancellationToken cancellationToken)
    {
        if (!CatalogUseCaseSupport.IsValidPage(query.Page, query.PageSize))
        {
            return UseCaseResult<SongTitlesResult>.ValidationFailed(
                $"Page must be at least 1 and page size between 1 and {MaxPageSize}.");
        }

        var includeUnpublished = query.Actor?.IsAdmin == true;
        var song = await songStore.FindByIdAsync(
            query.SongId, includeDeleted: true, cancellationToken);
        if (!IsVisible(song, includeUnpublished))
        {
            return UseCaseResult<SongTitlesResult>.NotFound("Song not found.");
        }

        var (items, totalCount) = await readStore.GetTitlesAsync(
            query.SongId, includeUnpublished, query.Page, query.PageSize,
            cancellationToken);

        return UseCaseResult<SongTitlesResult>.Success(
            new SongTitlesResult(items, query.Page, query.PageSize, totalCount));
    }

    private static bool IsVisible(Song? song, bool includeUnpublished) =>
        song is not null &&
        !song.IsDeleted &&
        song.MergedIntoId is null &&
        (includeUnpublished || song.Status == CatalogStatus.Published);
}
