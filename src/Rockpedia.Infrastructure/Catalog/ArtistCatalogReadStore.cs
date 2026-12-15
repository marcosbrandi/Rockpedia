using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.ArtistCatalog;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

/// <summary>
/// Server-side Artist Discography and Songbook projections.
/// Songbook first pages distinct canonical Song identities, then loads
/// only the selected Songs' visible Title associations as context.
/// </summary>
public sealed class ArtistCatalogReadStore(CatalogDbContext dbContext)
    : IArtistCatalogReadStore
{
    public async Task<(IReadOnlyList<Title> Items, int TotalCount)> GetDiscographyAsync(
        Guid artistId,
        bool includeUnpublished,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Titles.AsNoTracking()
            .Where(title => title.ArtistId == artistId && !title.IsDeleted);

        if (!includeUnpublished)
        {
            query = query.Where(title => title.Status == CatalogStatus.Published);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(title => title.OriginalReleaseDate == null)
            .ThenBy(title => title.OriginalReleaseDate!.Value)
            .ThenBy(title => title.Name)
            .ThenBy(title => title.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<ArtistSongbookItem> Items, int TotalCount)> GetSongbookAsync(
        Guid artistId,
        bool includeUnpublished,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var appearances = from titleSong in dbContext.TitleSongs.AsNoTracking()
                          join title in dbContext.Titles.AsNoTracking()
                              on titleSong.TitleId equals title.Id
                          join song in dbContext.Songs.AsNoTracking()
                              on titleSong.SongId equals song.Id
                          where title.ArtistId == artistId &&
                                !title.IsDeleted &&
                                !titleSong.IsDeleted &&
                                !song.IsDeleted
                          select new { title, song };

        if (!includeUnpublished)
        {
            appearances = appearances.Where(row =>
                row.title.Status == CatalogStatus.Published &&
                row.song.Status == CatalogStatus.Published);
        }

        var distinctSongs = appearances
            .Select(row => row.song)
            .Distinct();

        var totalCount = await distinctSongs.CountAsync(cancellationToken);
        var songs = await distinctSongs
            .OrderBy(song => song.Name)
            .ThenBy(song => song.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(song => new { song.Id, song.Name, song.Status })
            .ToListAsync(cancellationToken);

        if (songs.Count == 0)
        {
            return ([], totalCount);
        }

        var songIds = songs.Select(song => song.Id).ToList();
        var titleRows = await appearances
            .Where(row => songIds.Contains(row.song.Id))
            .OrderBy(row => row.title.Name)
            .ThenBy(row => row.title.Id)
            .Select(row => new
            {
                SongId = row.song.Id,
                TitleId = row.title.Id,
                TitleName = row.title.Name,
                TitleStatus = row.title.Status,
            })
            .ToListAsync(cancellationToken);

        var titlesBySong = titleRows
            .GroupBy(row => row.SongId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<ArtistSongbookTitleAppearance>)group
                    .Select(row => new ArtistSongbookTitleAppearance(
                        row.TitleId, row.TitleName, row.TitleStatus.ToStorageValue()))
                    .ToList());

        var result = songs.Select(song => new ArtistSongbookItem(
            song.Id,
            song.Name,
            song.Status.ToStorageValue(),
            titlesBySong.GetValueOrDefault(song.Id, []))).ToList();

        return (result, totalCount);
    }
}
