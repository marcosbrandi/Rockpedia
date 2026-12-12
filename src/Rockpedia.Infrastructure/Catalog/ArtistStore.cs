using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Artists;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

public sealed class ArtistStore(CatalogDbContext dbContext) : IArtistStore
{
    public Task<Artist?> FindByIdAsync(
        Guid artistId,
        bool includeDeleted,
        CancellationToken cancellationToken) =>
        dbContext.Artists.FirstOrDefaultAsync(
            artist => artist.Id == artistId && (includeDeleted || !artist.IsDeleted),
            cancellationToken);

    public void Add(Artist artist) => dbContext.Artists.Add(artist);

    public async Task<(IReadOnlyList<Artist> Items, int TotalCount)> SearchAsync(
        string? searchTerm,
        bool includeUnpublished,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Artists
            .AsNoTracking()
            .Where(artist => !artist.IsDeleted);

        if (!includeUnpublished)
        {
            query = query.Where(artist => artist.Status == CatalogStatus.Published);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(artist => artist.Name.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(artist => artist.Name)
            .ThenBy(artist => artist.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
