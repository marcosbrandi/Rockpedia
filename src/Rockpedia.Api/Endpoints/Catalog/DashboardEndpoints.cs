using Rockpedia.Application.Dashboard;

namespace Rockpedia.Api.Endpoints.Catalog;

/// <summary>
/// Public dashboard aggregation (step 3.4): Published-only indicators
/// with drill-down filters for the ranked sections. No authentication:
/// every number is computed over public records only.
/// </summary>
public static class DashboardEndpoints
{
    public static void MapDashboardEndpoints(this WebApplication app)
    {
        app.MapGet("/api/catalog/dashboard", async (
            Guid[]? genreIds, bool? matchAllGenres, bool? includeSubgenres,
            Guid? titleTypeId, Guid? artistId, int? decade,
            int? yearFrom, int? yearTo, int? minVotes, string? search,
            int? limit, DashboardQueryHandlers queries,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await queries.HandleAsync(
                new GetDashboardQuery(
                    genreIds, matchAllGenres ?? false, includeSubgenres ?? true,
                    titleTypeId, artistId, decade, yearFrom, yearTo, minVotes,
                    search, limit ?? 10),
                cancellationToken)))
            .WithTags("Catalog");
    }
}
