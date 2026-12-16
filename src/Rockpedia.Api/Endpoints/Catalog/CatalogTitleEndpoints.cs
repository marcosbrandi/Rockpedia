using Rockpedia.Application.Titles;
using Rockpedia.Application.TitleSongs;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record CreateTitleRequest(
    Guid ArtistId, Guid TitleTypeId, string Name,
    PartialDateRequest? OriginalReleaseDate = null, string? Description = null);
public sealed record RenameTitleRequest(string Name);
public sealed record UpdateTitleDetailsRequest(
    PartialDateRequest? OriginalReleaseDate = null, string? Description = null);
public sealed record ChangeTitleTypeRequest(Guid TitleTypeId);\npublic sealed record SetTitleLineUpRequest(Guid? LineUpId);
public sealed record AddTitleSongRequest(Guid TitleId, Guid SongId, int DefaultPosition);
public sealed record ChangeTitleSongPositionRequest(int DefaultPosition);

public static class CatalogTitleEndpoints
{
    public static void MapCatalogTitleEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/catalog/titles").WithTags("Catalog Titles");

        group.MapGet("/", async (
            string? searchTerm, Guid? artistId, int? page, int? pageSize,
            Guid[]? genreIds, bool? matchAllGenres, bool? includeSubgenres,
            TitleQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new SearchTitlesQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished),
                    searchTerm, artistId, page ?? 1, pageSize ?? 20,
                    genreIds, matchAllGenres ?? false, includeSubgenres ?? true),
                cancellationToken)));

        group.MapGet("/{titleId:guid}", async (
            Guid titleId, TitleQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetTitleQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), titleId),
                cancellationToken)));

        group.MapGet("/{titleId:guid}/songs", async (
            Guid titleId, TitleSongQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListTitleSongsQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), titleId),
                cancellationToken)));

        group.MapPost("/", async (
            CreateTitleRequest request, TitleCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new CreateTitleCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            request.ArtistId, request.TitleTypeId, request.Name,
                            request.OriginalReleaseDate?.ToInput(), request.Description),
                        cancellationToken),
                    successStatusCode: 201));

        group.MapPut("/{titleId:guid}", async (
            Guid titleId, RenameTitleRequest request, TitleCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RenameTitleCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        titleId, request.Name),
                    cancellationToken)));

        group.MapPut("/{titleId:guid}/details", async (
            Guid titleId, UpdateTitleDetailsRequest request, TitleCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new UpdateTitleDetailsCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        titleId, request.OriginalReleaseDate?.ToInput(),
                        request.Description),
                    cancellationToken)));

        group.MapPut("/{titleId:guid}/title-type", async (
            Guid titleId, ChangeTitleTypeRequest request, TitleCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new ChangeTitleTypeCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        titleId, request.TitleTypeId),
                    cancellationToken)));

        group.MapPut("/{titleId:guid}/line-up", async (
            Guid titleId, SetTitleLineUpRequest request, TitleCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SetTitleLineUpCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), titleId, request.LineUpId),
                    cancellationToken)));

        group.MapPost("/{titleId:guid}/publish", async (
            Guid titleId, bool? confirmUnpublishedArtist, TitleCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new PublishTitleCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), titleId,
                        confirmUnpublishedArtist ?? false),
                    cancellationToken)));

        group.MapPost("/{titleId:guid}/archive", async (
            Guid titleId, TitleCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new ArchiveTitleCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), titleId),
                    cancellationToken)));

        group.MapPost("/{titleId:guid}/republish", async (
            Guid titleId, TitleCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RepublishTitleCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), titleId),
                    cancellationToken)));

        group.MapPost("/{titleId:guid}/restore", async (
            Guid titleId, TitleCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreTitleCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), titleId),
                    cancellationToken)));

        group.MapDelete("/{titleId:guid}", async (
            Guid titleId, TitleCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeleteTitleCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), titleId),
                    cancellationToken)));

        var titleSongs = app.MapGroup("/api/catalog/title-songs").WithTags("Catalog Titles");

        titleSongs.MapPost("/", async (
            AddTitleSongRequest request, TitleSongCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddTitleSongCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            request.TitleId, request.SongId, request.DefaultPosition),
                        cancellationToken),
                    successStatusCode: 201));

        titleSongs.MapPut("/{titleSongId:guid}/position", async (
            Guid titleSongId, ChangeTitleSongPositionRequest request,
            TitleSongCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new ChangeTitleSongPositionCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        titleSongId, request.DefaultPosition),
                    cancellationToken)));

        titleSongs.MapPost("/{titleSongId:guid}/restore", async (
            Guid titleSongId, TitleSongCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreTitleSongCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), titleSongId),
                    cancellationToken)));

        titleSongs.MapDelete("/{titleSongId:guid}", async (
            Guid titleSongId, TitleSongCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeleteTitleSongCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), titleSongId),
                    cancellationToken)));
    }
}
