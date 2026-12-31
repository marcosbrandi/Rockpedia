using Rockpedia.Application.Artists;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record CreateArtistRequest(
    string Name, string? OriginCountryCode = null, string? OriginCity = null,
    PartialDateRequest? FormedDate = null, PartialDateRequest? EndedDate = null,
    string? Biography = null, string? Type = null);
public sealed record RenameArtistRequest(string Name);
public sealed record UpdateArtistDetailsRequest(
    string? OriginCountryCode = null, string? OriginCity = null,
    PartialDateRequest? FormedDate = null, PartialDateRequest? EndedDate = null,
    string? Biography = null);

public static class CatalogArtistEndpoints
{
    public static void MapCatalogArtistEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/catalog/artists").WithTags("Catalog Artists");

        group.MapGet("/", async (
            string? searchTerm, int? page, int? pageSize,
            ArtistQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new SearchArtistsQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished),
                    searchTerm, page ?? 1, pageSize ?? 20),
                cancellationToken)));

        group.MapGet("/{artistId:guid}", async (
            Guid artistId, ArtistQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetArtistQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), artistId),
                cancellationToken)));

        group.MapPost("/", async (
            CreateArtistRequest request, ArtistCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new CreateArtistCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext), request.Name,
                            request.OriginCountryCode, request.OriginCity,
                            request.FormedDate?.ToInput(), request.EndedDate?.ToInput(),
                            request.Biography, request.Type),
                        cancellationToken),
                    successStatusCode: 201));

        group.MapPut("/{artistId:guid}", async (
            Guid artistId, RenameArtistRequest request, ArtistCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RenameArtistCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        artistId, request.Name),
                    cancellationToken)));

        group.MapPut("/{artistId:guid}/details", async (
            Guid artistId, UpdateArtistDetailsRequest request, ArtistCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new UpdateArtistDetailsCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        artistId, request.OriginCountryCode, request.OriginCity,
                        request.FormedDate?.ToInput(), request.EndedDate?.ToInput(),
                        request.Biography),
                    cancellationToken)));

        group.MapPost("/{artistId:guid}/publish", async (
            Guid artistId, ArtistCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new PublishArtistCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), artistId),
                    cancellationToken)));

        group.MapPost("/{artistId:guid}/archive", async (
            Guid artistId, ArtistCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new ArchiveArtistCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), artistId),
                    cancellationToken)));

        group.MapPost("/{artistId:guid}/republish", async (
            Guid artistId, ArtistCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RepublishArtistCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), artistId),
                    cancellationToken)));

        group.MapPost("/{artistId:guid}/restore", async (
            Guid artistId, ArtistCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreArtistCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), artistId),
                    cancellationToken)));

        group.MapDelete("/{artistId:guid}", async (
            Guid artistId, ArtistCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeleteArtistCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), artistId),
                    cancellationToken)));
    }
}
