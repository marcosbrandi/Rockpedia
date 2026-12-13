using Rockpedia.Application.Common;

namespace Rockpedia.Api.Endpoints.Catalog;

/// <summary>
/// Shared HTTP plumbing for the new catalog endpoints, written fresh
/// against the slice-2 use cases. Legacy endpoints are not reused.
///
/// Until Auth-Gateway authentication lands in the final phase, write
/// endpoints only work in the Development environment with a development
/// Admin actor; outside Development the host already fails closed with
/// 404 for /api mutations, and the guard below keeps that behavior even
/// if the middleware changes. Reads run as a visitor and therefore only
/// see Published records (P2-14), unless the caller asks for
/// <c>includeUnpublished=true</c> in Development, which runs the read as
/// the development Admin so Draft/Archived records are visible to the
/// editors. Outside Development the parameter is ignored and reads stay
/// visitor-scoped, so unpublished records never leak (fail closed).
/// </summary>
internal static class CatalogEndpointSupport
{
    public static ActorContext DevelopmentAdmin(HttpContext httpContext) =>
        ActorContext.Admin("development-admin", CorrelationId(httpContext));

    public static ActorContext Visitor(HttpContext httpContext) =>
        ActorContext.Visitor(CorrelationId(httpContext));

    /// <summary>
    /// Actor for catalog reads: development Admin only when
    /// <paramref name="includeUnpublished"/> is true in Development;
    /// visitor otherwise, including when the parameter is sent outside
    /// Development.
    /// </summary>
    public static ActorContext ReadActor(
        HttpContext httpContext,
        IHostEnvironment environment,
        bool? includeUnpublished) =>
        includeUnpublished == true && environment.IsDevelopment()
            ? DevelopmentAdmin(httpContext)
            : Visitor(httpContext);

    public static bool WritesAllowed(IHostEnvironment environment) =>
        environment.IsDevelopment();

    public static IResult ToHttpResult<T>(UseCaseResult<T> result, int successStatusCode = 200) =>
        result.Status switch
        {
            UseCaseStatus.Succeeded => Results.Json(result.Value, statusCode: successStatusCode),
            UseCaseStatus.NotFound => Problem(404, result.Error),
            UseCaseStatus.ValidationFailed => Problem(400, result.Error),
            UseCaseStatus.Conflict => Problem(409, result.Error),
            UseCaseStatus.Forbidden => Problem(403, result.Error),
            _ => Problem(500, "Unexpected use-case outcome."),
        };

    private static IResult Problem(int statusCode, string? detail) =>
        Results.Problem(detail: detail, statusCode: statusCode);

    private static Guid CorrelationId(HttpContext httpContext)
    {
        var header = httpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault();
        return Guid.TryParse(header, out var correlationId) && correlationId != Guid.Empty
            ? correlationId
            : Guid.CreateVersion7();
    }
}
