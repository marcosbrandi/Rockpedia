using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Common;
using Rockpedia.Application.SongCatalog;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

/// <summary>
/// Server-side Song Titles projection: Titles where the Song appears,
/// joined with their Artist in one bounded query (no N+1).
/// </summary>
public sealed class SongCatalogReadStore(CatalogDbContext dbContext)
    : ISongCatalogReadStore
{
    public async Task<(IReadOnlyList<SongTitleItem> Items, int TotalCount)> GetTitlesAsync(
        Guid songId,
        bool includeUnpublished,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = from titleSong in dbContext.TitleSongs.AsNoTracking()
                    join title in dbContext.Titles.AsNoTracking()
                        on titleSong.TitleId equals title.Id
                    join artist in dbContext.Artists.AsNoTracking()
                        on title.ArtistId equals artist.Id
                    where titleSong.SongId == songId &&
                          !titleSong.IsDeleted &&
                          !title.IsDeleted && title.MergedIntoId == null &&
                          !artist.IsDeleted && artist.MergedIntoId == null
                    select new { titleSong, title, artist };

        if (!includeUnpublished)
        {
            query = query.Where(row =>
                row.title.Status == CatalogStatus.Published &&
                row.artist.Status == CatalogStatus.Published);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderBy(row => row.title.Name)
            .ThenBy(row => row.title.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var result = rows.Select(row => new SongTitleItem(
            row.title.Id,
            row.title.Name,
            row.artist.Id,
            row.artist.Name,
            row.artist.Status.ToStorageValue(),
            row.titleSong.DefaultPosition,
            PartialDateResult.From(row.title.OriginalReleaseDate),
            row.title.Status.ToStorageValue())).ToList();

        return (result, totalCount);
    }
}
