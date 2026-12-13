using Rockpedia.Application.Merge;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record MergeRequest(string EntityType, Guid SurvivorId, Guid LoserId);

/// <summary>
/// Record merge (P1-C): preview and execution for Artist, Person, Title
/// and Song duplicates. Both are Development-only until Auth-Gateway
/// authentication lands; outside Development they fail closed with 404,
/// like every other catalog write. A merged record's detail read returns
/// its payload with <c>mergedIntoId</c> naming the survivor, so clients
/// navigate to the canonical record.
/// </summary>
public static class CatalogMergeEndpoints
{
    public static void MapCatalogMergeEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/catalog/merge").WithTags("Catalog Merge");

        group.MapPost("/preview", async (
            MergeRequest request, MergeCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new PreviewMergeCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            request.EntityType, request.SurvivorId, request.LoserId),
                        cancellationToken)));

        group.MapPost("/execute", async (
            MergeRequest request, MergeCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new ExecuteMergeCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            request.EntityType, request.SurvivorId, request.LoserId),
                        cancellationToken)));
    }
}
