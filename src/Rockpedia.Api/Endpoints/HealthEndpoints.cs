using Microsoft.EntityFrameworkCore;
using Rockpedia.Api.Data;

namespace Rockpedia.Api.Endpoints;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/health/live", () =>
            Results.Ok(new { status = "Healthy", application = "Rockpedia.Api" }));

        endpoints.MapGet("/health/ready", async (
            RockpediaDbContext database,
            CancellationToken cancellationToken) =>
        {
            var canConnect = await database.Database.CanConnectAsync(cancellationToken);

            return canConnect
                ? Results.Ok(new { status = "Healthy", database = "Available" })
                : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        });

        endpoints.MapGet("/health/dashboard-events", (
            DashboardPostgresListenerHealth listenerHealth) =>
        {
            var snapshot = listenerHealth.Snapshot();
            if (!snapshot.Enabled)
                return Results.Ok(new { status = "Disabled", listener = snapshot });

            return snapshot.Connected
                ? Results.Ok(new { status = "Healthy", listener = snapshot })
                : Results.Json(
                    new { status = "Degraded", listener = snapshot },
                    statusCode: StatusCodes.Status503ServiceUnavailable);
        });

        return endpoints;
    }
}
