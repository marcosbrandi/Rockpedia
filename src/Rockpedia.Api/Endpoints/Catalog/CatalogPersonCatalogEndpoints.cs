using Rockpedia.Application.PersonCatalog;

namespace Rockpedia.Api.Endpoints.Catalog;

public static class CatalogPersonCatalogEndpoints
{
    public static void MapCatalogPersonCatalogEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/catalog/persons/{personId:guid}")
            .WithTags("Person Discography and Songbook");

        group.MapGet("/discography", async (
            Guid personId, int? page, int? pageSize,
            PersonCatalogQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetPersonDiscographyQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished),
                    personId, page ?? 1, pageSize ?? 20),
                cancellationToken)));

        group.MapGet("/songbook", async (
            Guid personId, int? page, int? pageSize,
            PersonCatalogQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetPersonSongbookQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished),
                    personId, page ?? 1, pageSize ?? 20),
                cancellationToken)));

        group.MapGet("/artists", async (
            Guid personId,
            PersonCatalogQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetPersonArtistsQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished),
                    personId),
                cancellationToken)));
    }
}
