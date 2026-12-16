using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Dashboard;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

/// <summary>
/// Loads the rows the dashboard aggregation needs, untracked. Aggregation
/// runs server-side in the Application handler (never in the browser);
/// the catalog is small in this phase, and the snapshot boundary lets the
/// queries move to database-side GROUP BY later without changing the API.
/// </summary>
public sealed class DashboardStore(CatalogDbContext dbContext) : IDashboardStore
{
    public async Task<DashboardSnapshot> LoadAsync(
        CancellationToken cancellationToken) =>
        new(
            await dbContext.Artists.AsNoTracking().ToListAsync(cancellationToken),
            await dbContext.Persons.AsNoTracking().ToListAsync(cancellationToken),
            await dbContext.Titles.AsNoTracking().ToListAsync(cancellationToken),
            await dbContext.TitleTypes.AsNoTracking().ToListAsync(cancellationToken),
            await dbContext.Songs.AsNoTracking().ToListAsync(cancellationToken),
            await dbContext.Releases.AsNoTracking().ToListAsync(cancellationToken),
            await dbContext.Recordings.AsNoTracking().ToListAsync(cancellationToken),
            await dbContext.TitleRatings.AsNoTracking().ToListAsync(cancellationToken),
            await dbContext.SongRatings.AsNoTracking().ToListAsync(cancellationToken),
            await dbContext.CollectionItems.AsNoTracking().ToListAsync(cancellationToken),
            await dbContext.Comments.AsNoTracking().ToListAsync(cancellationToken),
            await dbContext.TitleSongs.AsNoTracking().ToListAsync(cancellationToken),
            await dbContext.TitleGenres.AsNoTracking().ToListAsync(cancellationToken),
            await dbContext.SongGenres.AsNoTracking().ToListAsync(cancellationToken),
            await dbContext.Genres.AsNoTracking().ToListAsync(cancellationToken),
            await dbContext.Users.CountAsync(u => !u.IsDeleted, cancellationToken),
            await dbContext.RankingThresholdTiers.AsNoTracking()
                .OrderBy(tier => tier.Order).ToListAsync(cancellationToken));
}
