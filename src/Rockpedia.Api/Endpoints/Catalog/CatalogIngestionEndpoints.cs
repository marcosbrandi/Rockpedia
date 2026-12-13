using Rockpedia.Application.Ingestion;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record StartIngestionRunRequest(
    string AgentKey, string TargetType, Guid TargetId, string TargetName);
public sealed record PromoteIngestionRunRequest(IReadOnlyList<Guid> SelectedItemIds);

/// <summary>
/// Robot-button ingestion endpoints (owner design 2026-12-13): start a run
/// for an existing record, poll progress/items, Save promotes the checked
/// items, Cancel rejects everything. Admin-only; Development-only with the
/// development Admin actor and 404 elsewhere (fail closed) until
/// Auth-Gateway authentication. Without AI-Gateway configuration the start
/// endpoint answers 503 with the exact configuration keys.
/// </summary>
public static class CatalogIngestionEndpoints
{
    public static void MapCatalogIngestionEndpoints(this WebApplication app)
    {
        var ingestion = app.MapGroup("/api/catalog/ingestion").WithTags("Ingestion");

        ingestion.MapPost("/runs", async (
            StartIngestionRunRequest request, IngestionHandlers handlers,
            IIngestionRunQueue queue, IngestionLlmOptions llmOptions,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            if (!CatalogEndpointSupport.WritesAllowed(environment))
                return Results.NotFound();
            if (!llmOptions.IsConfigured)
                return Results.Problem(
                    detail: IngestionLlmOptions.NotConfiguredMessage, statusCode: 503);
            var result = await handlers.HandleAsync(
                new StartIngestionRunCommand(
                    CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                    request.AgentKey, request.TargetType, request.TargetId,
                    request.TargetName),
                cancellationToken);
            if (result.IsSuccess && result.Value is not null)
                queue.Enqueue(result.Value.Id);
            return CatalogEndpointSupport.ToHttpResult(result, successStatusCode: 202);
        });

        ingestion.MapGet("/runs/{runId:guid}", async (
            Guid runId, IngestionHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new GetIngestionRunQuery(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), runId),
                    cancellationToken)));

        ingestion.MapPost("/runs/{runId:guid}/promote", async (
            Guid runId, PromoteIngestionRunRequest request,
            IngestionHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new PromoteIngestionRunCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), runId,
                        request.SelectedItemIds ?? []),
                    cancellationToken)));

        ingestion.MapPost("/runs/{runId:guid}/cancel", async (
            Guid runId, IngestionHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new CancelIngestionRunCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), runId),
                    cancellationToken)));
    }
}
