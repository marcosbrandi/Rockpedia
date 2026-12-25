namespace Rockpedia.Api.Endpoints.Catalog;

/// <summary>
/// Server-to-browser invalidation stream for the public dashboard.
/// Event payloads contain only a timestamp; clients refetch authoritative
/// aggregate data through the existing dashboard query endpoint.
/// </summary>
public static class DashboardEventEndpoints
{
    public static void MapDashboardEventEndpoints(this WebApplication app)
    {
        app.MapGet("/api/events/dashboard", (
            HttpContext context,
            DashboardEventStream eventStream) =>
        {
            context.Response.Headers.CacheControl = "no-cache";
            context.Response.Headers["X-Accel-Buffering"] = "no";

            return TypedResults.ServerSentEvents(
                eventStream.Subscribe(context.RequestAborted));
        })
        .AllowAnonymous()
        .WithTags("Events");
    }
}
