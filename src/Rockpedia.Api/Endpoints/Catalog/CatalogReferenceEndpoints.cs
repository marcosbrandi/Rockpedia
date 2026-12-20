using Rockpedia.Application.CatalogReferences;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record CreateCatalogReferenceRequest(
    Guid SourceId, string TargetType, Guid TargetId, string? Note, string? Locator);
public sealed record UpdateCatalogReferenceRequest(string? Note, string? Locator);

/// <summary>General bibliographic links for Artist, Person, Title and Song.</summary>
public static class CatalogReferenceEndpoints
{
    public static void MapCatalogReferenceEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/catalog/references").WithTags("Catalog References");

        group.MapGet("/", async (
            string targetType, Guid targetId, bool? includeUnpublished, bool? includeDeleted,
            CatalogReferenceQueryHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken ct) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListCatalogReferencesQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished),
                    targetType, targetId, includeDeleted == true), ct)));

        group.MapPost("/", async (
            CreateCatalogReferenceRequest request, CatalogReferenceCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext, CancellationToken ct) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new CreateCatalogReferenceCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        request.SourceId, request.TargetType, request.TargetId,
                        request.Note, request.Locator), ct), successStatusCode: 201));

        group.MapPut("/{referenceId:guid}", async (
            Guid referenceId, UpdateCatalogReferenceRequest request,
            CatalogReferenceCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken ct) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new UpdateCatalogReferenceCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        referenceId, request.Note, request.Locator), ct)));

        group.MapDelete("/{referenceId:guid}", async (
            Guid referenceId, CatalogReferenceCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext, CancellationToken ct) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new DeleteCatalogReferenceCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), referenceId), ct)));

        group.MapPost("/{referenceId:guid}/restore", async (
            Guid referenceId, CatalogReferenceCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext, CancellationToken ct) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreCatalogReferenceCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), referenceId), ct)));
    }
}
