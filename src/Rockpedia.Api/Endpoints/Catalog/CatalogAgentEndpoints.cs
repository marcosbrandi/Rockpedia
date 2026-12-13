using Rockpedia.Application.Agents;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record SaveAgentDefinitionVersionRequest(
    int ExpectedVersion, string MarkdownContent, string? ChangeNote);

/// <summary>
/// Agents tab endpoints (owner design 2026-12-13): administrators list
/// the ingestion agents and refine their Markdown definitions, saving a
/// new version each time. Admin-only data; until Auth-Gateway
/// authentication lands they run only in Development with the
/// development Admin actor and fail closed with 404 elsewhere, like the
/// audit explorer. No agent execution here — that is the next slice.
/// </summary>
public static class CatalogAgentEndpoints
{
    public static void MapCatalogAgentEndpoints(this WebApplication app)
    {
        var agents = app.MapGroup("/api/catalog/agents").WithTags("Agents");

        agents.MapGet("/", async (
            AgentDefinitionHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new ListAgentDefinitionsQuery(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext)),
                    cancellationToken)));

        agents.MapGet("/{key}", async (
            string key, AgentDefinitionHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new GetAgentDefinitionQuery(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), key),
                    cancellationToken)));

        agents.MapGet("/{key}/versions/{versionNumber:int}", async (
            string key, int versionNumber, AgentDefinitionHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new GetAgentDefinitionVersionQuery(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        key, versionNumber),
                    cancellationToken)));

        agents.MapPut("/{key}", async (
            string key, SaveAgentDefinitionVersionRequest request,
            AgentDefinitionHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SaveAgentDefinitionVersionCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), key,
                        request.ExpectedVersion, request.MarkdownContent,
                        request.ChangeNote),
                    cancellationToken)));

        agents.MapPost("/{key}/activate", async (
            string key, AgentDefinitionHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new ActivateAgentDefinitionCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), key),
                    cancellationToken)));

        agents.MapPost("/{key}/deactivate", async (
            string key, AgentDefinitionHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new DeactivateAgentDefinitionCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), key),
                    cancellationToken)));
    }
}
