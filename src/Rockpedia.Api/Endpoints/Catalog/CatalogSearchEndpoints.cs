using Rockpedia.Application.CatalogSearch;

namespace Rockpedia.Api.Endpoints.Catalog;

public static class CatalogSearchEndpoints
{
    public static void MapCatalogSearchEndpoints(this WebApplication app)
    {
        app.MapGet("/api/catalog/search", async (
            string? q, string? type, int? page, int? pageSize,
            bool? includeUnpublished,
            GlobalSearchQueryHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new SearchCatalogQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished),
                    q, type, page ?? 1, pageSize ?? 20),
                cancellationToken)))
            .WithTags("Catalog Search")
            .WithName("SearchCatalog");
    }
}
