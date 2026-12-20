using Rockpedia.Application.Sources;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record CreateSourceRequest(
    string Title, string Type, string? AuthorOrPublisher, int? Year, string? Url);
public sealed record UpdateSourceRequest(
    string Title, string Type, string? AuthorOrPublisher, int? Year, string? Url);
public sealed record AddEvidenceRequest(
    Guid SourceId, string TargetType, Guid TargetId, string? Note, string? Locator);
public sealed record UpdateEvidenceRequest(string? Note, string? Locator);

/// <summary>
/// Source/Evidence endpoints (owner-approved design, 2026-12-13). Reads
/// are public (active sources; evidence only for Published facts);
/// <c>includeUnpublished=true</c> in Development reads as the development
/// Admin. Writes follow the catalog rule: Development-only, fail-closed
/// 404 elsewhere until Auth-Gateway authentication lands.
/// </summary>
public static class CatalogSourceEndpoints
{
    public static void MapCatalogSourceEndpoints(this WebApplication app)
    {
        var sources = app.MapGroup("/api/catalog/sources").WithTags("Catalog Sources");
        var evidence = app.MapGroup("/api/catalog/evidence").WithTags("Catalog Evidence");

        sources.MapGet("/", async (
            SourceQueryHandlers handlers, string? search, bool? includeUnpublished, bool? includeDeleted,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListSourcesQuery(
                    CatalogEndpointSupport.ReadActor(
                        httpContext, environment, includeUnpublished),
                    search, includeDeleted == true),
                cancellationToken)));

        sources.MapGet("/{sourceId:guid}", async (
            Guid sourceId, SourceQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetSourceQuery(
                    CatalogEndpointSupport.ReadActor(
                        httpContext, environment, includeUnpublished),
                    sourceId),
                cancellationToken)));

        sources.MapGet("/{sourceId:guid}/evidence", async (
            Guid sourceId, SourceQueryHandlers handlers, bool? includeUnpublished, bool? includeDeleted,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListEvidenceBySourceQuery(
                    CatalogEndpointSupport.ReadActor(
                        httpContext, environment, includeUnpublished),
                    sourceId, includeDeleted == true),
                cancellationToken)));

        sources.MapPost("/", async (
            CreateSourceRequest request, SourceCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new CreateSourceCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            request.Title, request.Type, request.AuthorOrPublisher,
                            request.Year, request.Url),
                        cancellationToken),
                    successStatusCode: 201));

        sources.MapPut("/{sourceId:guid}", async (
            Guid sourceId, UpdateSourceRequest request,
            SourceCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new UpdateSourceCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), sourceId,
                        request.Title, request.Type, request.AuthorOrPublisher,
                        request.Year, request.Url),
                    cancellationToken)));

        sources.MapPost("/{sourceId:guid}/activate", async (
            Guid sourceId, SourceCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new ActivateSourceCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), sourceId),
                    cancellationToken)));

        sources.MapPost("/{sourceId:guid}/deactivate", async (
            Guid sourceId, SourceCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new DeactivateSourceCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), sourceId),
                    cancellationToken)));

        sources.MapPost("/{sourceId:guid}/restore", async (
            Guid sourceId, SourceCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreSourceCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), sourceId),
                    cancellationToken)));

        sources.MapDelete("/{sourceId:guid}", async (
            Guid sourceId, SourceCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeleteSourceCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), sourceId),
                    cancellationToken)));

        evidence.MapGet("/", async (
            SourceQueryHandlers handlers, string targetType, Guid targetId,
            bool? includeUnpublished, bool? includeDeleted, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListEvidenceByTargetQuery(
                    CatalogEndpointSupport.ReadActor(
                        httpContext, environment, includeUnpublished),
                    targetType, targetId, includeDeleted == true),
                cancellationToken)));

        evidence.MapPost("/", async (
            AddEvidenceRequest request, SourceCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddEvidenceCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            request.SourceId, request.TargetType, request.TargetId,
                            request.Note, request.Locator),
                        cancellationToken),
                    successStatusCode: 201));

        evidence.MapPut("/{evidenceId:guid}", async (
            Guid evidenceId, UpdateEvidenceRequest request,
            SourceCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new UpdateEvidenceCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        evidenceId, request.Note, request.Locator),
                    cancellationToken)));

        evidence.MapPost("/{evidenceId:guid}/restore", async (
            Guid evidenceId, SourceCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreEvidenceCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        evidenceId),
                    cancellationToken)));

        evidence.MapDelete("/{evidenceId:guid}", async (
            Guid evidenceId, SourceCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeleteEvidenceCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        evidenceId),
                    cancellationToken)));
    }
}
