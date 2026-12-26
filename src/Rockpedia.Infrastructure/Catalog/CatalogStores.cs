using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.LineUps;
using Rockpedia.Application.Songs;
using Rockpedia.Application.Titles;
using Rockpedia.Application.TitleSongs;
using Rockpedia.Application.TitleTypes;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

public sealed class LineUpStore(CatalogDbContext dbContext) : ILineUpStore
{
    public Task<LineUp?> FindByIdAsync(
        Guid lineUpId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.LineUps.FirstOrDefaultAsync(
            lineUp => lineUp.Id == lineUpId && (includeDeleted || !lineUp.IsDeleted),
            cancellationToken);

    public void Add(LineUp lineUp) => dbContext.LineUps.Add(lineUp);

    public async Task<IReadOnlyList<LineUp>> ListByArtistAsync(
        Guid artistId, bool includeUnpublished, CancellationToken cancellationToken)
    {
        var query = dbContext.LineUps.AsNoTracking()
            .Where(lineUp => lineUp.ArtistId == artistId && !lineUp.IsDeleted);
        if (!includeUnpublished)
        {
            query = query.Where(lineUp => lineUp.Status == CatalogStatus.Published);
        }

        return await query
            .OrderBy(lineUp => lineUp.Name)
            .ThenBy(lineUp => lineUp.Id)
            .ToListAsync(cancellationToken);
    }
}

public sealed class TitleStore(CatalogDbContext dbContext) : ITitleStore
{
    public Task<Title?> FindByIdAsync(
        Guid titleId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.Titles.FirstOrDefaultAsync(
            title => title.Id == titleId && (includeDeleted || !title.IsDeleted),
            cancellationToken);

    public void Add(Title title) => dbContext.Titles.Add(title);

    public async Task<(IReadOnlyList<Title> Items, int TotalCount)> SearchAsync(
        string? searchTerm, Guid? artistId, bool includeUnpublished,
        int page, int pageSize, CancellationToken cancellationToken,
        IReadOnlyList<IReadOnlyList<Guid>>? genreGroups = null,
        bool matchAllGenres = false)
    {
        var query = dbContext.Titles.AsNoTracking().Where(title => !title.IsDeleted);
        if (!includeUnpublished)
        {
            query = query.Where(title => title.Status == CatalogStatus.Published);
        }

        if (artistId is not null)
        {
            query = query.Where(title => title.ArtistId == artistId);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(title => title.Name.ToLower().Contains(term));
        }

        // Direct TitleGenre filter (step 3.3): OR matches any selected
        // group, AND requires every group; groups already include
        // subgenres when the caller asked for them.
        if (genreGroups is { Count: > 0 })
        {
            if (matchAllGenres)
            {
                foreach (var group in genreGroups)
                {
                    var genreIds = group.ToList();
                    query = query.Where(title => dbContext.TitleGenres.Any(
                        titleGenre => titleGenre.TitleId == title.Id &&
                                      !titleGenre.IsDeleted &&
                                      genreIds.Contains(titleGenre.GenreId)));
                }
            }
            else
            {
                var genreIds = genreGroups.SelectMany(group => group).Distinct().ToList();
                query = query.Where(title => dbContext.TitleGenres.Any(
                    titleGenre => titleGenre.TitleId == title.Id &&
                                  !titleGenre.IsDeleted &&
                                  genreIds.Contains(titleGenre.GenreId)));
            }
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(title => title.Name)
            .ThenBy(title => title.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, totalCount);
    }
}

public sealed class SongStore(CatalogDbContext dbContext) : ISongStore
{
    public Task<Song?> FindByIdAsync(
        Guid songId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.Songs.FirstOrDefaultAsync(
            song => song.Id == songId && (includeDeleted || !song.IsDeleted),
            cancellationToken);

    public void Add(Song song) => dbContext.Songs.Add(song);

    public async Task<(IReadOnlyList<Song> Items, int TotalCount)> SearchAsync(
        string? searchTerm, bool includeUnpublished, int page, int pageSize,
        CancellationToken cancellationToken,
        IReadOnlyList<IReadOnlyList<Guid>>? genreGroups = null,
        bool matchAllGenres = false)
    {
        var query = dbContext.Songs.AsNoTracking().Where(song => !song.IsDeleted);
        if (!includeUnpublished)
        {
            query = query.Where(song => song.Status == CatalogStatus.Published);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(song => song.Name.ToLower().Contains(term));
        }

        // Direct SongGenre filter (step 3.3), independent of Title genres.
        if (genreGroups is { Count: > 0 })
        {
            if (matchAllGenres)
            {
                foreach (var group in genreGroups)
                {
                    var genreIds = group.ToList();
                    query = query.Where(song => dbContext.SongGenres.Any(
                        songGenre => songGenre.SongId == song.Id &&
                                     !songGenre.IsDeleted &&
                                     genreIds.Contains(songGenre.GenreId)));
                }
            }
            else
            {
                var genreIds = genreGroups.SelectMany(group => group).Distinct().ToList();
                query = query.Where(song => dbContext.SongGenres.Any(
                    songGenre => songGenre.SongId == song.Id &&
                                 !songGenre.IsDeleted &&
                                 genreIds.Contains(songGenre.GenreId)));
            }
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(song => song.Name)
            .ThenBy(song => song.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, totalCount);
    }
}

public sealed class TitleSongStore(CatalogDbContext dbContext) : ITitleSongStore
{
    public Task<TitleSong?> FindByIdAsync(
        Guid titleSongId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.TitleSongs.FirstOrDefaultAsync(
            titleSong => titleSong.Id == titleSongId &&
                         (includeDeleted || !titleSong.IsDeleted),
            cancellationToken);

    public void Add(TitleSong titleSong) => dbContext.TitleSongs.Add(titleSong);

    public async Task<IReadOnlyList<TitleSongResult>> ListByTitleAsync(
        Guid titleId, bool includeUnpublishedSongs, CancellationToken cancellationToken) =>
        await (
            from titleSong in dbContext.TitleSongs.AsNoTracking()
            join song in dbContext.Songs.AsNoTracking()
                on titleSong.SongId equals song.Id into songGroup
            from song in songGroup.DefaultIfEmpty()
            join survivorCandidate in dbContext.Songs.AsNoTracking()
                on (song == null ? (Guid?)null : song.MergedIntoId) equals (Guid?)survivorCandidate.Id into survivorGroup
            from survivor in survivorGroup.DefaultIfEmpty()
            where titleSong.TitleId == titleId && !titleSong.IsDeleted
            orderby titleSong.DefaultPosition, titleSong.Id
            select new TitleSongResult(
                titleSong.Id, titleSong.TitleId, titleSong.SongId,
                titleSong.DefaultPosition, titleSong.IsDeleted,
                titleSong.CreatedAt, titleSong.UpdatedAt,
                song != null &&
                ((!song.IsDeleted &&
                  (includeUnpublishedSongs || song.Status == CatalogStatus.Published)) ||
                 (song.MergedIntoId != null && survivor != null && !survivor.IsDeleted &&
                  (includeUnpublishedSongs || survivor.Status == CatalogStatus.Published)))
                    ? song.Name : null))
            .ToListAsync(cancellationToken);
}

public sealed class TitleTypeStore(CatalogDbContext dbContext) : ITitleTypeStore
{
    public Task<TitleType?> FindByIdAsync(
        Guid titleTypeId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.TitleTypes.FirstOrDefaultAsync(
            titleType => titleType.Id == titleTypeId &&
                         (includeDeleted || !titleType.IsDeleted),
            cancellationToken);

    public void Add(TitleType titleType) => dbContext.TitleTypes.Add(titleType);

    public async Task<IReadOnlyList<TitleType>> ListAsync(
        bool includeInactive, CancellationToken cancellationToken, bool includeDeleted = false)
    {
        var query = dbContext.TitleTypes.AsNoTracking();
        if (!includeDeleted) query = query.Where(titleType => !titleType.IsDeleted);
        if (!includeInactive)
        {
            query = query.Where(titleType => titleType.IsActive);
        }

        return await query
            .OrderBy(titleType => titleType.Name)
            .ThenBy(titleType => titleType.Id)
            .ToListAsync(cancellationToken);
    }
}
