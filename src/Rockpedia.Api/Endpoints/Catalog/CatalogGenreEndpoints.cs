using Rockpedia.Application.Genres;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record CreateGenreRequest(
    string CanonicalName, Guid? ParentGenreId = null,
    string? Description = null, int DisplayOrder = 0);
public sealed record RenameGenreRequest(string CanonicalName);
public sealed record UpdateGenreDetailsRequest(
    string? Description = null, int DisplayOrder = 0);
public sealed record SetGenreParentRequest(Guid? ParentGenreId = null);
public sealed record AddGenreAliasRequest(
    string Alias, string AliasType, string? Note = null,
    bool OverrideCanonicalCollision = false);
public sealed record AddGenreAssignmentRequest(Guid GenreId);

public static class CatalogGenreEndpoints
{
    public static void MapCatalogGenreEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/catalog/genres").WithTags("Catalog Genres");

        group.MapGet("/", async (
            GenreQueryHandlers handlers, bool? includeUnpublished, bool? includeDeleted,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListGenresQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), includeDeleted == true),
                cancellationToken)));

        group.MapGet("/{genreId:guid}", async (
            Guid genreId, GenreQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetGenreQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), genreId),
                cancellationToken)));

        group.MapPost("/", async (
            CreateGenreRequest request, GenreCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new CreateGenreCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            request.CanonicalName, request.ParentGenreId,
                            request.Description, request.DisplayOrder),
                        cancellationToken),
                    successStatusCode: 201));

        group.MapPut("/{genreId:guid}", async (
            Guid genreId,
            RenameGenreRequest request, GenreCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RenameGenreCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), genreId, request.CanonicalName),
                    cancellationToken)));

        group.MapPut("/{genreId:guid}/details", async (
            Guid genreId,
            UpdateGenreDetailsRequest request, GenreCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new UpdateGenreDetailsCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), genreId,
                        request.Description, request.DisplayOrder),
                    cancellationToken)));

        group.MapPut("/{genreId:guid}/parent", async (
            Guid genreId,
            SetGenreParentRequest request, GenreCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SetGenreParentCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), genreId, request.ParentGenreId),
                    cancellationToken)));

        group.MapPost("/{genreId:guid}/activate", async (
            Guid genreId,
            GenreCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new ActivateGenreCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), genreId),
                    cancellationToken)));

        group.MapPost("/{genreId:guid}/deactivate", async (
            Guid genreId,
            GenreCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new DeactivateGenreCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), genreId),
                    cancellationToken)));

        group.MapPost("/{genreId:guid}/restore", async (
            Guid genreId,
            GenreCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreGenreCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), genreId),
                    cancellationToken)));

        group.MapDelete("/{genreId:guid}", async (
            Guid genreId,
            GenreCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeleteGenreCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), genreId),
                    cancellationToken)));

        group.MapGet("/{genreId:guid}/aliases", async (
            Guid genreId, GenreQueryHandlers handlers, bool? includeUnpublished, bool? includeDeleted,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListGenreAliasesQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), genreId, includeDeleted == true),
                cancellationToken)));

        group.MapPost("/{genreId:guid}/aliases", async (
            Guid genreId,
            AddGenreAliasRequest request, GenreCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddGenreAliasCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext), genreId,
                            request.Alias, request.AliasType, request.Note,
                            request.OverrideCanonicalCollision),
                        cancellationToken),
                    successStatusCode: 201));

        group = app.MapGroup("/api/catalog/genre-aliases").WithTags("Catalog Genres");

        group.MapPost("/{aliasId:guid}/restore", async (
            Guid aliasId,
            GenreCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreGenreAliasCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), aliasId),
                    cancellationToken)));

        group.MapDelete("/{aliasId:guid}", async (
            Guid aliasId,
            GenreCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeleteGenreAliasCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), aliasId),
                    cancellationToken)));

        group = app.MapGroup("/api/catalog/titles").WithTags("Catalog Genres");

        group.MapGet("/{titleId:guid}/genres", async (
            Guid titleId, GenreQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListTitleGenresQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), titleId),
                cancellationToken)));

        group.MapPost("/{titleId:guid}/genres", async (
            Guid titleId,
            AddGenreAssignmentRequest request, GenreCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddTitleGenreCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext), titleId, request.GenreId),
                        cancellationToken),
                    successStatusCode: 201));

        group = app.MapGroup("/api/catalog/songs").WithTags("Catalog Genres");

        group.MapGet("/{songId:guid}/genres", async (
            Guid songId, GenreQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListSongGenresQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), songId),
                cancellationToken)));

        group.MapPost("/{songId:guid}/genres", async (
            Guid songId,
            AddGenreAssignmentRequest request, GenreCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddSongGenreCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext), songId, request.GenreId),
                        cancellationToken),
                    successStatusCode: 201));

        group = app.MapGroup("/api/catalog/title-genres").WithTags("Catalog Genres");

        group.MapPost("/{titleGenreId:guid}/restore", async (
            Guid titleGenreId,
            GenreCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreTitleGenreCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), titleGenreId),
                    cancellationToken)));

        group.MapDelete("/{titleGenreId:guid}", async (
            Guid titleGenreId,
            GenreCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeleteTitleGenreCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), titleGenreId),
                    cancellationToken)));

        group = app.MapGroup("/api/catalog/song-genres").WithTags("Catalog Genres");

        group.MapPost("/{songGenreId:guid}/restore", async (
            Guid songGenreId,
            GenreCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreSongGenreCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), songGenreId),
                    cancellationToken)));

        group.MapDelete("/{songGenreId:guid}", async (
            Guid songGenreId,
            GenreCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeleteSongGenreCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), songGenreId),
                    cancellationToken)));
    }
}
