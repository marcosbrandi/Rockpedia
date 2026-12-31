using Rockpedia.Application.SongCatalog;

namespace Rockpedia.Api.Endpoints.Catalog;

public static class CatalogSongCatalogEndpoints
{
    public static void MapCatalogSongCatalogEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/catalog/songs/{songId:guid}")
            .WithTags("Song Titles");

        group.MapGet("/titles", async (
            Guid songId,
            int? page,
            int? pageSize,
            SongCatalogQueryHandlers handlers,
            bool? includeUnpublished,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetSongTitlesQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished),
                    songId,
                    page ?? 1,
                    pageSize ?? 20),
                cancellationToken)));
    }
}
