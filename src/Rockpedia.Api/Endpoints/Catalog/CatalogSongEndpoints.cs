using Rockpedia.Application.Songs;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record CreateSongRequest(string Name, string? Description = null);
public sealed record RenameSongRequest(string Name);
public sealed record UpdateSongDetailsRequest(string? Description = null);

public static class CatalogSongEndpoints
{
    public static void MapCatalogSongEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/catalog/songs").WithTags("Catalog Songs");

        group.MapGet("/", async (
            string? searchTerm, int? page, int? pageSize,
            Guid[]? genreIds, bool? matchAllGenres, bool? includeSubgenres,
            SongQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new SearchSongsQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished),
                    searchTerm, page ?? 1, pageSize ?? 20,
                    genreIds, matchAllGenres ?? false, includeSubgenres ?? true),
                cancellationToken)));

        group.MapGet("/{songId:guid}", async (
            Guid songId, SongQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetSongQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), songId),
                cancellationToken)));

        group.MapPost("/", async (
            CreateSongRequest request, SongCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new CreateSongCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext), request.Name,
                            request.Description),
                        cancellationToken),
                    successStatusCode: 201));

        group.MapPut("/{songId:guid}", async (
            Guid songId, RenameSongRequest request, SongCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RenameSongCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        songId, request.Name),
                    cancellationToken)));

        group.MapPut("/{songId:guid}/details", async (
            Guid songId, UpdateSongDetailsRequest request, SongCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new UpdateSongDetailsCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        songId, request.Description),
                    cancellationToken)));

        group.MapPost("/{songId:guid}/publish", async (
            Guid songId, SongCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new PublishSongCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), songId),
                    cancellationToken)));

        group.MapPost("/{songId:guid}/archive", async (
            Guid songId, SongCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new ArchiveSongCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), songId),
                    cancellationToken)));

        group.MapPost("/{songId:guid}/republish", async (
            Guid songId, SongCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RepublishSongCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), songId),
                    cancellationToken)));

        group.MapPost("/{songId:guid}/restore", async (
            Guid songId, SongCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreSongCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), songId),
                    cancellationToken)));

        group.MapDelete("/{songId:guid}", async (
            Guid songId, SongCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeleteSongCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), songId),
                    cancellationToken)));
    }
}
