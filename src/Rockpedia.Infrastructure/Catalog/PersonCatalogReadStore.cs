using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.PersonCatalog;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

/// <summary>Server-side Person Discography and Songbook projections.</summary>
public sealed class PersonCatalogReadStore(CatalogDbContext db) : IPersonCatalogReadStore
{
    public async Task<(IReadOnlyList<PersonDiscographyItem> Items, int TotalCount)> GetDiscographyAsync(
        Guid personId, bool includeUnpublished, int page, int pageSize, CancellationToken cancellationToken)
    {
        var songCreditTitles =
            from credit in db.SongCredits.AsNoTracking()
            join association in db.TitleSongs.AsNoTracking() on credit.SongId equals association.SongId
            join song in db.Songs.AsNoTracking() on credit.SongId equals song.Id
            where credit.PersonId == personId && !credit.IsDeleted &&
                  !association.IsDeleted && !song.IsDeleted && song.MergedIntoId == null
            select new { association.TitleId, song.Status };
        if (!includeUnpublished)
            songCreditTitles = songCreditTitles.Where(x => x.Status == CatalogStatus.Published);

        var titleIds = db.TitleCredits.AsNoTracking()
            .Where(c => c.PersonId == personId && !c.IsDeleted)
            .Select(c => c.TitleId)
            .Union(songCreditTitles.Select(x => x.TitleId));

        var query = from title in db.Titles.AsNoTracking()
                    join id in titleIds on title.Id equals id
                    where !title.IsDeleted && title.MergedIntoId == null
                    select title;
        if (!includeUnpublished)
            query = query.Where(t => t.Status == CatalogStatus.Published);

        var total = await query.CountAsync(cancellationToken);
        var titles = await query.OrderBy(t => t.Name).ThenBy(t => t.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        var items = titles.Select(t => new PersonDiscographyItem(
            t.Id, t.Name, t.TitleTypeId, PartialDateResult.From(t.OriginalReleaseDate),
            t.Status.ToStorageValue())).ToList();
        return (items, total);
    }

    public async Task<(IReadOnlyList<PersonSongbookItem> Items, int TotalCount)> GetSongbookAsync(
        Guid personId, bool includeUnpublished, int page, int pageSize, CancellationToken cancellationToken)
    {
        var creditedSongs = db.SongCredits.AsNoTracking()
            .Where(c => c.PersonId == personId && !c.IsDeleted)
            .Join(db.Songs.AsNoTracking(), c => c.SongId, s => s.Id, (c, s) => s)
            .Where(s => !s.IsDeleted && s.MergedIntoId == null);
        if (!includeUnpublished)
            creditedSongs = creditedSongs.Where(s => s.Status == CatalogStatus.Published);

        var total = await creditedSongs.Select(s => s.Id).Distinct().CountAsync(cancellationToken);
        var songs = await creditedSongs.GroupBy(s => new { s.Id, s.Name, s.Status })
            .Select(g => new { g.Key.Id, g.Key.Name, g.Key.Status })
            .OrderBy(s => s.Name).ThenBy(s => s.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        if (songs.Count == 0) return ([], total);

        var ids = songs.Select(s => s.Id).ToList();
        var roles = await (from credit in db.SongCredits.AsNoTracking()
                           join role in db.Roles.AsNoTracking() on credit.RoleId equals role.Id
                           where ids.Contains(credit.SongId) && credit.PersonId == personId &&
                                 !credit.IsDeleted && !role.IsDeleted
                           orderby credit.DisplayOrder ?? int.MaxValue, role.CanonicalName, credit.Id
                           select new { credit.SongId, Role = new PersonSongbookRole(
                               role.Id, role.CanonicalName, credit.CreditedAs, credit.CreditDetail, credit.DisplayOrder) })
            .ToListAsync(cancellationToken);

        var appearancesQuery = from association in db.TitleSongs.AsNoTracking()
                               join title in db.Titles.AsNoTracking() on association.TitleId equals title.Id
                               where ids.Contains(association.SongId) && !association.IsDeleted &&
                                     !title.IsDeleted && title.MergedIntoId == null
                               select new { association.SongId, Title = title };
        if (!includeUnpublished)
            appearancesQuery = appearancesQuery.Where(x => x.Title.Status == CatalogStatus.Published);
        var appearances = await appearancesQuery
            .OrderBy(x => x.Title.Name).ThenBy(x => x.Title.Id)
            .Select(x => new { x.SongId, x.Title.Id, x.Title.Name, x.Title.Status, x.Title.ArtistId })
            .ToListAsync(cancellationToken);

        var roleLookup = roles.GroupBy(x => x.SongId).ToDictionary(
            g => g.Key, g => (IReadOnlyList<PersonSongbookRole>)g.Select(x => x.Role).ToList());
        var appearanceLookup = appearances.GroupBy(x => x.SongId).ToDictionary(
            g => g.Key, g => (IReadOnlyList<PersonSongbookTitleAppearance>)g.Select(x =>
                new PersonSongbookTitleAppearance(x.Id, x.Name, x.Status.ToStorageValue(), x.ArtistId)).ToList());

        var result = songs.Select(s => new PersonSongbookItem(
            s.Id, s.Name, s.Status.ToStorageValue(),
            roleLookup.GetValueOrDefault(s.Id, []),
            appearanceLookup.GetValueOrDefault(s.Id, []))).ToList();
        return (result, total);
    }

    public async Task<IReadOnlyList<PersonArtistItem>> GetArtistsAsync(
        Guid personId, bool includeUnpublished, CancellationToken cancellationToken)
    {
        // Two bounded queries: the solo-artist link and line-up memberships.
        var soloQuery = from person in db.Persons.AsNoTracking()
                        join artist in db.Artists.AsNoTracking()
                            on person.ArtistId equals artist.Id
                        where person.Id == personId &&
                              !artist.IsDeleted && artist.MergedIntoId == null
                        select artist;
        if (!includeUnpublished)
            soloQuery = soloQuery.Where(a => a.Status == CatalogStatus.Published);
        var soloArtists = await soloQuery.ToListAsync(cancellationToken);

        var memberQuery = from member in db.LineUpMembers.AsNoTracking()
                          join lineUp in db.LineUps.AsNoTracking()
                              on member.LineUpId equals lineUp.Id
                          join artist in db.Artists.AsNoTracking()
                              on lineUp.ArtistId equals artist.Id
                          where member.PersonId == personId &&
                                !member.IsDeleted &&
                                !lineUp.IsDeleted &&
                                !artist.IsDeleted && artist.MergedIntoId == null
                          select new { artist, lineUp };
        if (!includeUnpublished)
            memberQuery = memberQuery.Where(x =>
                x.artist.Status == CatalogStatus.Published &&
                x.lineUp.Status == CatalogStatus.Published);
        var memberships = await memberQuery.ToListAsync(cancellationToken);

        var items = soloArtists
            .Select(a => new PersonArtistItem(
                a.Id, a.Name, a.Status.ToStorageValue(), "Solo artist", null, null))
            .Concat(memberships.Select(x => new PersonArtistItem(
                x.artist.Id, x.artist.Name, x.artist.Status.ToStorageValue(),
                "Line-up member", x.lineUp.Id, x.lineUp.DisplayName)))
            .Distinct()
            .OrderBy(i => i.ArtistName)
            .ThenBy(i => i.Relationship)
            .ThenBy(i => i.LineUpName)
            .ToList();
        return items;
    }
}
