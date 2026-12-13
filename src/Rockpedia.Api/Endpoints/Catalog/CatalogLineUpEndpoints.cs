using Rockpedia.Application.Common;
using Rockpedia.Application.LineUps;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record PartialDateRequest(string Value, string? Precision = null)
{
    public PartialDateInput ToInput() => new(Value, Precision);
}

public sealed record CreateLineUpRequest(
    Guid ArtistId, string? Name, PartialDateRequest? StartDate, PartialDateRequest? EndDate);
public sealed record RenameLineUpRequest(string Name);
public sealed record SetLineUpDatesRequest(PartialDateRequest? StartDate, PartialDateRequest? EndDate);
public sealed record SetLineUpDifferentiatorRequest(string? Differentiator);

public static class CatalogLineUpEndpoints
{
    public static void MapCatalogLineUpEndpoints(this WebApplication app)
    {
        app.MapGet("/api/catalog/artists/{artistId:guid}/line-ups", async (
            Guid artistId, LineUpQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListArtistLineUpsQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), artistId),
                cancellationToken)))
            .WithTags("Catalog Line-Ups");

        var group = app.MapGroup("/api/catalog/line-ups").WithTags("Catalog Line-Ups");

        group.MapGet("/{lineUpId:guid}", async (
            Guid lineUpId, LineUpQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetLineUpQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), lineUpId),
                cancellationToken)));

        group.MapPost("/", async (
            CreateLineUpRequest request, LineUpCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new CreateLineUpCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            request.ArtistId, request.Name,
                            request.StartDate?.ToInput(), request.EndDate?.ToInput()),
                        cancellationToken),
                    successStatusCode: 201));

        group.MapPut("/{lineUpId:guid}", async (
            Guid lineUpId, RenameLineUpRequest request, LineUpCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RenameLineUpCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        lineUpId, request.Name),
                    cancellationToken)));

        group.MapPut("/{lineUpId:guid}/dates", async (
            Guid lineUpId, SetLineUpDatesRequest request, LineUpCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SetLineUpDatesCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), lineUpId,
                        request.StartDate?.ToInput(), request.EndDate?.ToInput()),
                    cancellationToken)));

        group.MapPut("/{lineUpId:guid}/differentiator", async (
            Guid lineUpId, SetLineUpDifferentiatorRequest request,
            LineUpCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SetLineUpDifferentiatorCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        lineUpId, request.Differentiator),
                    cancellationToken)));

        group.MapPost("/{lineUpId:guid}/publish", async (
            Guid lineUpId, LineUpCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new PublishLineUpCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), lineUpId),
                    cancellationToken)));

        group.MapPost("/{lineUpId:guid}/archive", async (
            Guid lineUpId, LineUpCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new ArchiveLineUpCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), lineUpId),
                    cancellationToken)));

        group.MapPost("/{lineUpId:guid}/republish", async (
            Guid lineUpId, LineUpCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RepublishLineUpCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), lineUpId),
                    cancellationToken)));

        group.MapPost("/{lineUpId:guid}/restore", async (
            Guid lineUpId, LineUpCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreLineUpCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), lineUpId),
                    cancellationToken)));

        group.MapDelete("/{lineUpId:guid}", async (
            Guid lineUpId, LineUpCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeleteLineUpCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), lineUpId),
                    cancellationToken)));
    }
}
