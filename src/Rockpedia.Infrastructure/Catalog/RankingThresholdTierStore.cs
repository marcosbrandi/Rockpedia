using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Dashboard;
using Rockpedia.Domain.Community;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

public sealed class RankingThresholdTierStore(CatalogDbContext dbContext)
    : IRankingThresholdTierStore
{
    public async Task<IReadOnlyList<RankingThresholdTier>> ListAsync(
        CancellationToken cancellationToken) =>
        await dbContext.RankingThresholdTiers
            .OrderBy(tier => tier.Order)
            .ToListAsync(cancellationToken);
}
