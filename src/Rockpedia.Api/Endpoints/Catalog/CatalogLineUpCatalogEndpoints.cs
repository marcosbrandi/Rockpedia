using Rockpedia.Application.LineUpCatalog;

namespace Rockpedia.Api.Endpoints.Catalog;

public static class CatalogLineUpCatalogEndpoints
{
    public static void MapCatalogLineUpCatalogEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/catalog/line-ups/{lineUpId:guid}")
            .WithTags("Line-up Discography and Songbook");

        group.MapGet("/discography", async (
            Guid lineUpId, int? page, int? pageSize,
            LineUpCatalogQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetLineUpDiscographyQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished),
                    lineUpId, page ?? 1, pageSize ?? 20), cancellationToken)));

        group.MapGet("/songbook", async (
            Guid lineUpId, int? page, int? pageSize,
            LineUpCatalogQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetLineUpSongbookQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished),
                    lineUpId, page ?? 1, pageSize ?? 20), cancellationToken)));
    }
}
