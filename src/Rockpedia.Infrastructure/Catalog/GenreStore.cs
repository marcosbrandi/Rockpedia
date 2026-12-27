using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Genres;
using Rockpedia.Domain.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

public sealed class GenreStore(CatalogDbContext dbContext) : IGenreStore
{
    public Task<Genre?> FindByIdAsync(
        Guid genreId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.Genres.FirstOrDefaultAsync(
            genre => genre.Id == genreId && (includeDeleted || !genre.IsDeleted),
            cancellationToken);

    public void Add(Genre genre) => dbContext.Genres.Add(genre);

    public async Task<IReadOnlyList<Genre>> ListAsync(
        bool includeInactive, CancellationToken cancellationToken, bool includeDeleted = false)
    {
        var query = dbContext.Genres.AsNoTracking();
        if (!includeDeleted) query = query.Where(genre => !genre.IsDeleted);
        if (!includeInactive)
        {
            query = query.Where(genre => genre.IsActive);
        }

        return await query
            .OrderBy(genre => genre.DisplayOrder)
            .ThenBy(genre => genre.CanonicalName)
            .ThenBy(genre => genre.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Genre?> FindLiveByNormalizedNameAsync(
        string normalizedName, CancellationToken cancellationToken) =>
        dbContext.Genres.AsNoTracking().FirstOrDefaultAsync(
            genre => genre.NormalizedCanonicalName == normalizedName && !genre.IsDeleted,
            cancellationToken);

    public Task<Genre?> FindLiveBySlugAsync(
        string slug, CancellationToken cancellationToken) =>
        dbContext.Genres.AsNoTracking().FirstOrDefaultAsync(
            genre => genre.Slug == slug && !genre.IsDeleted,
            cancellationToken);

    public async Task<IReadOnlyList<Genre>> ListLiveChildrenAsync(
        Guid parentGenreId, CancellationToken cancellationToken) =>
        await dbContext.Genres.AsNoTracking()
            .Where(genre => genre.ParentGenreId == parentGenreId && !genre.IsDeleted)
            .OrderBy(genre => genre.DisplayOrder)
            .ThenBy(genre => genre.Id)
            .ToListAsync(cancellationToken);

    public Task<GenreAlias?> FindAliasByIdAsync(
        Guid genreAliasId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.GenreAliases.FirstOrDefaultAsync(
            alias => alias.Id == genreAliasId && (includeDeleted || !alias.IsDeleted),
            cancellationToken);

    public void AddAlias(GenreAlias alias) => dbContext.GenreAliases.Add(alias);

    public async Task<IReadOnlyList<GenreAlias>> ListAliasesAsync(
        Guid genreId, CancellationToken cancellationToken, bool includeDeleted = false) =>
        await dbContext.GenreAliases.AsNoTracking()
            .Where(alias => alias.GenreId == genreId && (includeDeleted || !alias.IsDeleted))
            .OrderBy(alias => alias.Alias)
            .ThenBy(alias => alias.Id)
            .ToListAsync(cancellationToken);

    public Task<int> CountLiveAliasesWithNormalizedAsync(
        string normalizedAlias, Guid excludeGenreId, CancellationToken cancellationToken) =>
        dbContext.GenreAliases.CountAsync(
            alias => alias.NormalizedAlias == normalizedAlias &&
                     alias.GenreId != excludeGenreId && !alias.IsDeleted,
            cancellationToken);

    public async Task<IReadOnlySet<string>> ListAmbiguousAliasNamesAsync(
        IReadOnlyCollection<string> normalizedAliases, Guid excludeGenreId,
        CancellationToken cancellationToken) =>
        (await dbContext.GenreAliases.AsNoTracking()
            .Where(alias => normalizedAliases.Contains(alias.NormalizedAlias) &&
                            alias.GenreId != excludeGenreId && !alias.IsDeleted)
            .Select(alias => alias.NormalizedAlias)
            .Distinct()
            .ToListAsync(cancellationToken))
        .ToHashSet(StringComparer.Ordinal);

    public Task<TitleGenre?> FindTitleGenreByIdAsync(
        Guid titleGenreId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.TitleGenres.FirstOrDefaultAsync(
            titleGenre => titleGenre.Id == titleGenreId &&
                          (includeDeleted || !titleGenre.IsDeleted),
            cancellationToken);

    public Task<TitleGenre?> FindTitleGenreAsync(
        Guid titleId, Guid genreId, bool includeDeleted,
        CancellationToken cancellationToken) =>
        dbContext.TitleGenres.FirstOrDefaultAsync(
            titleGenre => titleGenre.TitleId == titleId &&
                          titleGenre.GenreId == genreId &&
                          (includeDeleted || !titleGenre.IsDeleted),
            cancellationToken);

    public void AddTitleGenre(TitleGenre titleGenre) =>
        dbContext.TitleGenres.Add(titleGenre);

    public async Task<IReadOnlyList<TitleGenre>> ListTitleGenresAsync(
        Guid titleId, CancellationToken cancellationToken) =>
        await dbContext.TitleGenres.AsNoTracking()
            .Where(titleGenre => titleGenre.TitleId == titleId && !titleGenre.IsDeleted)
            .OrderBy(titleGenre => titleGenre.CreatedAt)
            .ThenBy(titleGenre => titleGenre.Id)
            .ToListAsync(cancellationToken);

    public Task<SongGenre?> FindSongGenreByIdAsync(
        Guid songGenreId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.SongGenres.FirstOrDefaultAsync(
            songGenre => songGenre.Id == songGenreId &&
                         (includeDeleted || !songGenre.IsDeleted),
            cancellationToken);

    public Task<SongGenre?> FindSongGenreAsync(
        Guid songId, Guid genreId, bool includeDeleted,
        CancellationToken cancellationToken) =>
        dbContext.SongGenres.FirstOrDefaultAsync(
            songGenre => songGenre.SongId == songId &&
                         songGenre.GenreId == genreId &&
                         (includeDeleted || !songGenre.IsDeleted),
            cancellationToken);

    public void AddSongGenre(SongGenre songGenre) =>
        dbContext.SongGenres.Add(songGenre);

    public async Task<IReadOnlyList<SongGenre>> ListSongGenresAsync(
        Guid songId, CancellationToken cancellationToken) =>
        await dbContext.SongGenres.AsNoTracking()
            .Where(songGenre => songGenre.SongId == songId && !songGenre.IsDeleted)
            .OrderBy(songGenre => songGenre.CreatedAt)
            .ThenBy(songGenre => songGenre.Id)
            .ToListAsync(cancellationToken);
}
