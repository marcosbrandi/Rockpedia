using Rockpedia.Application.Roles;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record CreateRoleRequest(
    string CanonicalName, string Category, string? Description = null,
    int DisplayOrder = 0);
public sealed record RenameRoleRequest(string CanonicalName);
public sealed record UpdateRoleDetailsRequest(
    string Category, string? Description = null, int DisplayOrder = 0);
public sealed record RoleContextRequest(string Context);
public sealed record AddRoleAliasRequest(
    string Alias, string? Note = null,
    bool OverrideCanonicalCollision = false);

public static class CatalogRoleEndpoints
{
    public static void MapCatalogRoleEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/catalog/roles").WithTags("Catalog Roles");

        group.MapGet("/", async (
            string? context, RoleQueryHandlers handlers, bool? includeUnpublished, bool? includeDeleted,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListRolesQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), context, includeDeleted == true),
                cancellationToken)));

        group.MapGet("/{roleId:guid}", async (
            Guid roleId, RoleQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetRoleQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), roleId),
                cancellationToken)));

        group.MapPost("/", async (
            CreateRoleRequest request, RoleCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new CreateRoleCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            request.CanonicalName, request.Category,
                            request.Description, request.DisplayOrder),
                        cancellationToken),
                    successStatusCode: 201));

        group.MapPut("/{roleId:guid}", async (
            Guid roleId, RenameRoleRequest request, RoleCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RenameRoleCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        roleId, request.CanonicalName),
                    cancellationToken)));

        group.MapPut("/{roleId:guid}/details", async (
            Guid roleId, UpdateRoleDetailsRequest request,
            RoleCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new UpdateRoleDetailsCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), roleId,
                        request.Category, request.Description, request.DisplayOrder),
                    cancellationToken)));

        group.MapPost("/{roleId:guid}/activate", async (
            Guid roleId, RoleCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new ActivateRoleCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), roleId),
                    cancellationToken)));

        group.MapPost("/{roleId:guid}/deactivate", async (
            Guid roleId, RoleCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new DeactivateRoleCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), roleId),
                    cancellationToken)));

        group.MapPost("/{roleId:guid}/restore", async (
            Guid roleId, RoleCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreRoleCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), roleId),
                    cancellationToken)));

        group.MapDelete("/{roleId:guid}", async (
            Guid roleId, RoleCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeleteRoleCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), roleId),
                    cancellationToken)));

        group.MapPost("/{roleId:guid}/contexts", async (
            Guid roleId, RoleContextRequest request, RoleCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddRoleContextCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            roleId, request.Context),
                        cancellationToken),
                    successStatusCode: 201));

        group.MapDelete("/{roleId:guid}/contexts/{context}", async (
            Guid roleId, string context, RoleCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RemoveRoleContextCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        roleId, context),
                    cancellationToken)));

        group.MapGet("/{roleId:guid}/aliases", async (
            Guid roleId, RoleQueryHandlers handlers, bool? includeUnpublished, bool? includeDeleted,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListRoleAliasesQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), roleId, includeDeleted == true),
                cancellationToken)));

        group.MapPost("/{roleId:guid}/aliases", async (
            Guid roleId, AddRoleAliasRequest request, RoleCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddRoleAliasCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            roleId, request.Alias, request.Note,
                            request.OverrideCanonicalCollision),
                        cancellationToken),
                    successStatusCode: 201));

        var aliases = app.MapGroup("/api/catalog/role-aliases")
            .WithTags("Catalog Roles");
        aliases.MapPost("/{aliasId:guid}/restore", async (
            Guid aliasId, RoleCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreRoleAliasCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), aliasId),
                    cancellationToken)));
        aliases.MapDelete("/{aliasId:guid}", async (
            Guid aliasId, RoleCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeleteRoleAliasCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), aliasId),
                    cancellationToken)));
    }
}
