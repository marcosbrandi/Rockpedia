using System.Text;
using Rockpedia.Application.Auditing;

namespace Rockpedia.Api.Endpoints.Catalog;

/// <summary>
/// Audit explorer and access-log endpoints (P2-15). Admin-only data;
/// until Auth-Gateway authentication lands they run only in Development
/// with the development Admin actor and fail closed with 404 elsewhere,
/// like catalog writes. Exports and reveals are audit-logged by the
/// handlers.
/// </summary>
public static class AuditAccessEndpoints
{
    public static void MapAuditAccessEndpoints(this WebApplication app)
    {
        var audit = app.MapGroup("/api/catalog/audit").WithTags("Audit");

        audit.MapGet("/events", async (
            DateTimeOffset? from, DateTimeOffset? to, string? actorId,
            string? actorType, string? entityType, Guid? entityId,
            string? operation, string? outcome, Guid? correlationId,
            int? page, int? pageSize,
            AuditQueryHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.SearchAsync(
                    CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                    new AuditEventFilter(
                        from, to, actorId, actorType, entityType, entityId,
                        operation, outcome, correlationId,
                        page ?? 1, pageSize ?? 50),
                    cancellationToken)));

        audit.MapGet("/events/{id:guid}", async (
            Guid id, AuditQueryHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.GetDetailAsync(
                    CatalogEndpointSupport.DevelopmentAdmin(httpContext), id,
                    cancellationToken)));

        audit.MapGet("/history/{entityType}/{entityId:guid}", async (
            string entityType, Guid entityId, int? page, int? pageSize,
            AuditQueryHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.GetHistoryAsync(
                    CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                    entityType, entityId, page ?? 1, pageSize ?? 50,
                    cancellationToken)));

        audit.MapGet("/integrity", async (
            AuditQueryHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.VerifyIntegrityAsync(
                    CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                    cancellationToken)));

        audit.MapGet("/export", async (
            string? format, DateTimeOffset? from, DateTimeOffset? to,
            string? actorId, string? actorType, string? entityType,
            Guid? entityId, string? operation, string? outcome,
            Guid? correlationId,
            AuditQueryHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
        {
            if (!CatalogEndpointSupport.WritesAllowed(environment))
            {
                return Results.NotFound();
            }

            var result = await handlers.ExportAsync(
                CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                new AuditEventFilter(
                    from, to, actorId, actorType, entityType, entityId,
                    operation, outcome, correlationId),
                format ?? "csv",
                cancellationToken);
            return result.IsSuccess && result.Value is { } export
                ? Results.File(
                    Encoding.UTF8.GetBytes(export.Content),
                    export.ContentType,
                    export.FileName)
                : CatalogEndpointSupport.ToHttpResult(result);
        });

        var access = app.MapGroup("/api/catalog/access").WithTags("Access Log");

        access.MapGet("/statistics", async (
            DateTimeOffset? from, DateTimeOffset? to,
            AccessQueryHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.StatisticsAsync(
                    CatalogEndpointSupport.DevelopmentAdmin(httpContext), from, to,
                    cancellationToken)));

        access.MapGet("/logs", async (
            DateTimeOffset? from, DateTimeOffset? to, string? method,
            string? pathContains, int? statusCode, int? page, int? pageSize,
            AccessQueryHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.SearchAsync(
                    CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                    new AccessLogFilter(
                        from, to, method, pathContains, statusCode,
                        page ?? 1, pageSize ?? 50),
                    cancellationToken)));

        access.MapPost("/logs/{id:guid}/reveal", async (
            Guid id, AccessQueryHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.RevealAsync(
                    CatalogEndpointSupport.DevelopmentAdmin(httpContext), id,
                    cancellationToken)));
    }
}
