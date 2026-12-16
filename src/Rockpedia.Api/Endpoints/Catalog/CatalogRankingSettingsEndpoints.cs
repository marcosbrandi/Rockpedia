using Rockpedia.Application.Dashboard;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record SaveRankingSettingsRequest(IReadOnlyList<RankingThresholdTierInput> Tiers);

public static class CatalogRankingSettingsEndpoints
{
    public static void MapCatalogRankingSettingsEndpoints(this WebApplication app)
    {
        var settings = app.MapGroup("/api/admin/settings/rankings").WithTags("Administration");

        settings.MapGet("/", async (
            RankingSettingsHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new GetRankingSettingsQuery(CatalogEndpointSupport.DevelopmentAdmin(httpContext)),
                    cancellationToken)));

        settings.MapPut("/", async (
            SaveRankingSettingsRequest request, RankingSettingsHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SaveRankingSettingsCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), request.Tiers),
                    cancellationToken)));

        settings.MapPost("/preview", async (
            SaveRankingSettingsRequest request, RankingSettingsHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new PreviewRankingSettingsQuery(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), request.Tiers),
                    cancellationToken)));
    }
}
