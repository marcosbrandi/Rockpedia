using Rockpedia.Application.TitleCatalog;

namespace Rockpedia.Api.Endpoints.Catalog;

public static class CatalogTitleCatalogEndpoints
{
    public static void MapCatalogTitleCatalogEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/catalog/titles/{titleId:guid}")
            .WithTags("Title Releases and Formats");

        group.MapGet("/releases", async (
            Guid titleId,
            int? page,
            int? pageSize,
            TitleCatalogQueryHandlers handlers,
            bool? includeUnpublished,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetTitleReleasesQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished),
                    titleId,
                    page ?? 1,
                    pageSize ?? 20),
                cancellationToken)));
    }
}
