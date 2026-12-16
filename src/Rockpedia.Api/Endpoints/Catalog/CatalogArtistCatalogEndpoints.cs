using Rockpedia.Application.ArtistCatalog;

namespace Rockpedia.Api.Endpoints.Catalog;

public static class CatalogArtistCatalogEndpoints
{
    public static void MapCatalogArtistCatalogEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/catalog/artists/{artistId:guid}")
            .WithTags("Artist Discography and Songbook");

        group.MapGet("/discography", async (
            Guid artistId,
            int? page,
            int? pageSize,
            ArtistCatalogQueryHandlers handlers,
            bool? includeUnpublished,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetArtistDiscographyQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished),
                    artistId,
                    page ?? 1,
                    pageSize ?? 20),
                cancellationToken)));

        group.MapGet("/songbook", async (
            Guid artistId,
            int? page,
            int? pageSize,
            ArtistCatalogQueryHandlers handlers,
            bool? includeUnpublished,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetArtistSongbookQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished),
                    artistId,
                    page ?? 1,
                    pageSize ?? 20),
                cancellationToken)));
    }
}
