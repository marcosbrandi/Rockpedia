using Rockpedia.Application.TitleTypes;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record CreateTitleTypeRequest(string Code, string Name);
public sealed record RenameTitleTypeRequest(string Name);
public sealed record SetTitleTypeEligibilityRequest(
    bool IsCollectionEligible, bool IsRatingEligible);

public static class CatalogTitleTypeEndpoints
{
    public static void MapCatalogTitleTypeEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/catalog/title-types").WithTags("Catalog Title Types");

        group.MapGet("/", async (
            TitleTypeQueryHandlers handlers, bool? includeUnpublished, bool? includeDeleted,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListTitleTypesQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), includeDeleted == true),
                cancellationToken)));

        group.MapPost("/", async (
            CreateTitleTypeRequest request, TitleTypeCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new CreateTitleTypeCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            request.Code, request.Name),
                        cancellationToken),
                    successStatusCode: 201));

        group.MapPut("/{titleTypeId:guid}", async (
            Guid titleTypeId, RenameTitleTypeRequest request,
            TitleTypeCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RenameTitleTypeCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        titleTypeId, request.Name),
                    cancellationToken)));

        group.MapPut("/{titleTypeId:guid}/eligibility", async (
            Guid titleTypeId, SetTitleTypeEligibilityRequest request,
            TitleTypeCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SetTitleTypeEligibilityCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), titleTypeId,
                        request.IsCollectionEligible, request.IsRatingEligible),
                    cancellationToken)));

        group.MapPost("/{titleTypeId:guid}/activate", async (
            Guid titleTypeId, TitleTypeCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new ActivateTitleTypeCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), titleTypeId),
                    cancellationToken)));

        group.MapPost("/{titleTypeId:guid}/deactivate", async (
            Guid titleTypeId, TitleTypeCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new DeactivateTitleTypeCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), titleTypeId),
                    cancellationToken)));

        group.MapPost("/{titleTypeId:guid}/restore", async (
            Guid titleTypeId, TitleTypeCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreTitleTypeCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), titleTypeId),
                    cancellationToken)));

        group.MapDelete("/{titleTypeId:guid}", async (
            Guid titleTypeId, TitleTypeCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeleteTitleTypeCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), titleTypeId),
                    cancellationToken)));
    }
}
