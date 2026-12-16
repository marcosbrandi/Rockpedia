using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.CatalogSearch;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

/// <summary>
/// PostgreSQL-backed global catalog search. Predicates, visibility, counts
/// and paging execute in the database. Aliases resolve to canonical records.
/// </summary>
public sealed class GlobalSearchReadStore(CatalogDbContext db) : IGlobalSearchReadStore
{
    public async Task<IReadOnlyList<GlobalSearchGroup>> SearchAsync(
        string query, string normalizedQuery, string? type, bool includeUnpublished,
        int page, int pageSize, CancellationToken cancellationToken)
    {
        var lowerQuery = query.ToLowerInvariant();
        var groups = new List<GlobalSearchGroup>(4);

        if (type is null or "artist")
        {
            var artists = db.Artists.AsNoTracking()
                .Where(x => !x.IsDeleted && x.MergedIntoId == null);
            if (!includeUnpublished)
                artists = artists.Where(x => x.Status == CatalogStatus.Published);
            artists = artists.Where(x =>
                x.Name.ToLower().Contains(lowerQuery) ||
                db.ArtistAliases.Any(a => a.ArtistId == x.Id && !a.IsDeleted &&
                    a.NormalizedAlias.Contains(normalizedQuery)));

            var total = await artists.CountAsync(cancellationToken);
            var rows = await artists.OrderBy(x => x.Name.ToLower()).ThenBy(x => x.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(x => new { x.Id, x.Name, MatchedByAlias = !x.Name.ToLower().Contains(lowerQuery) })
                .ToListAsync(cancellationToken);
            groups.Add(new GlobalSearchGroup("artist", "Artists", total,
                rows.Select(x => new GlobalSearchItem(
                    x.Id, x.Name, "artist", $"/artists/{x.Id}", null, x.MatchedByAlias)).ToList()));
        }

        if (type is null or "person")
        {
            var persons = db.Persons.AsNoTracking()
                .Where(x => !x.IsDeleted && x.MergedIntoId == null);
            if (!includeUnpublished)
                persons = persons.Where(x => x.Status == CatalogStatus.Published);
            persons = persons.Where(x =>
                x.BirthName.ToLower().Contains(lowerQuery) ||
                db.PersonAliases.Any(a => a.PersonId == x.Id && !a.IsDeleted &&
                    a.NormalizedAlias.Contains(normalizedQuery)));

            var total = await persons.CountAsync(cancellationToken);
            var rows = await persons.OrderBy(x => x.BirthName.ToLower()).ThenBy(x => x.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(x => new { x.Id, Name = x.BirthName, MatchedByAlias = !x.BirthName.ToLower().Contains(lowerQuery) })
                .ToListAsync(cancellationToken);
            groups.Add(new GlobalSearchGroup("person", "People", total,
                rows.Select(x => new GlobalSearchItem(
                    x.Id, x.Name, "person", $"/persons/{x.Id}", null, x.MatchedByAlias)).ToList()));
        }

        if (type is null or "title")
        {
            var titles = from title in db.Titles.AsNoTracking()
                         join artist in db.Artists.AsNoTracking() on title.ArtistId equals artist.Id
                         where !title.IsDeleted && title.MergedIntoId == null &&
                               !artist.IsDeleted && artist.MergedIntoId == null
                         select new { title, artist };
            if (!includeUnpublished)
                titles = titles.Where(x =>
                    x.title.Status == CatalogStatus.Published &&
                    x.artist.Status == CatalogStatus.Published);
            titles = titles.Where(x => x.title.Name.ToLower().Contains(lowerQuery));

            var total = await titles.CountAsync(cancellationToken);
            var rows = await titles.OrderBy(x => x.title.Name.ToLower()).ThenBy(x => x.title.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(x => new { x.title.Id, x.title.Name, ArtistName = x.artist.Name })
                .ToListAsync(cancellationToken);
            groups.Add(new GlobalSearchGroup("title", "Titles", total,
                rows.Select(x => new GlobalSearchItem(
                    x.Id, x.Name, "title", $"/titles/{x.Id}", x.ArtistName, false)).ToList()));
        }

        if (type is null or "song")
        {
            var songs = db.Songs.AsNoTracking()
                .Where(x => !x.IsDeleted && x.MergedIntoId == null);
            if (!includeUnpublished)
                songs = songs.Where(x => x.Status == CatalogStatus.Published);
            songs = songs.Where(x => x.Name.ToLower().Contains(lowerQuery));

            var total = await songs.CountAsync(cancellationToken);
            var rows = await songs.OrderBy(x => x.Name.ToLower()).ThenBy(x => x.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(x => new { x.Id, x.Name })
                .ToListAsync(cancellationToken);
            groups.Add(new GlobalSearchGroup("song", "Songs", total,
                rows.Select(x => new GlobalSearchItem(
                    x.Id, x.Name, "song", $"/songs/{x.Id}", null, false)).ToList()));
        }

        return groups;
    }
}
