using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.LineUpCatalog;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

/// <summary>Read-only projections over the explicit Title.LineUpId association (PC-05).</summary>
public sealed class LineUpCatalogReadStore(CatalogDbContext db) : ILineUpCatalogReadStore
{
    public async Task<(IReadOnlyList<Title> Items, int TotalCount)> GetDiscographyAsync(
        Guid lineUpId, bool includeUnpublished, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = db.Titles.AsNoTracking()
            .Where(t => t.LineUpId == lineUpId && !t.IsDeleted && t.MergedIntoId == null);
        if (!includeUnpublished)
            query = query.Where(t => t.Status == CatalogStatus.Published);

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(t => t.Name).ThenBy(t => t.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    public async Task<(IReadOnlyList<LineUpSongbookItem> Items, int TotalCount)> GetSongbookAsync(
        Guid lineUpId, bool includeUnpublished, int page, int pageSize, CancellationToken cancellationToken)
    {
        var appearances =
            from association in db.TitleSongs.AsNoTracking()
            join title in db.Titles.AsNoTracking() on association.TitleId equals title.Id
            join song in db.Songs.AsNoTracking() on association.SongId equals song.Id
            where title.LineUpId == lineUpId && !title.IsDeleted && title.MergedIntoId == null &&
                  !association.IsDeleted && !song.IsDeleted && song.MergedIntoId == null
            select new { title, song };

        if (!includeUnpublished)
            appearances = appearances.Where(x =>
                x.title.Status == CatalogStatus.Published && x.song.Status == CatalogStatus.Published);

        var distinctSongs = appearances.Select(x => x.song).Distinct();
        var total = await distinctSongs.CountAsync(cancellationToken);
        var songs = await distinctSongs.OrderBy(s => s.Name).ThenBy(s => s.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(s => new { s.Id, s.Name, s.Status })
            .ToListAsync(cancellationToken);
        if (songs.Count == 0) return ([], total);

        var ids = songs.Select(s => s.Id).ToList();
        var titleRows = await appearances.Where(x => ids.Contains(x.song.Id))
            .OrderBy(x => x.title.Name).ThenBy(x => x.title.Id)
            .Select(x => new { SongId = x.song.Id, x.title.Id, x.title.Name, x.title.Status })
            .ToListAsync(cancellationToken);

        var titlesBySong = titleRows.GroupBy(x => x.SongId).ToDictionary(
            g => g.Key,
            g => (IReadOnlyList<LineUpSongbookTitleAppearance>)g.Select(x =>
                new LineUpSongbookTitleAppearance(x.Id, x.Name, x.Status.ToStorageValue())).ToList());

        return (songs.Select(s => new LineUpSongbookItem(
            s.Id, s.Name, s.Status.ToStorageValue(), titlesBySong.GetValueOrDefault(s.Id, []))).ToList(), total);
    }
}
