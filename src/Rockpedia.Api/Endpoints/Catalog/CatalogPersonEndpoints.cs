using Rockpedia.Application.Persons;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record CreatePersonRequest(
    string BirthName, Guid? ArtistId = null,
    PartialDateRequest? BirthDate = null, string? BirthPlace = null,
    PartialDateRequest? DeathDate = null, string? DeathPlace = null,
    string? Biography = null, string? SoloArtistName = null);
public sealed record RenamePersonRequest(string BirthName);
public sealed record UpdatePersonDetailsRequest(
    PartialDateRequest? BirthDate = null, string? BirthPlace = null,
    PartialDateRequest? DeathDate = null, string? DeathPlace = null,
    string? Biography = null);
public sealed record LinkPersonArtistRequest(Guid ArtistId);
public sealed record AddPersonAliasRequest(
    string Alias, string AliasType, PartialDateRequest? ValidFrom = null,
    PartialDateRequest? ValidTo = null, string? Note = null,
    int? DisplayOrder = null,
    bool OverrideCanonicalCollision = false);
public sealed record AddArtistAliasRequest(
    string Alias, string AliasType, PartialDateRequest? ValidFrom = null,
    PartialDateRequest? ValidTo = null, string? Note = null,
    int? DisplayOrder = null,
    bool OverrideCanonicalCollision = false);
public sealed record AddPersonActivityPeriodRequest(
    Guid? ActivityTypeId = null, PartialDateRequest? StartDate = null,
    PartialDateRequest? EndDate = null, bool IsOngoing = false,
    string? Note = null);
public sealed record AddPersonDefaultRoleRequest(
    Guid RoleId, int? DisplayOrder = null);
public sealed record CreatePersonActivityTypeRequest(string Code, string Name);
public sealed record RenamePersonActivityTypeRequest(string Name);

public static class CatalogPersonEndpoints
{
    public static void MapCatalogPersonEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/catalog/persons").WithTags("Catalog Persons");

        group.MapGet("/", async (
            string? searchTerm, int? page, int? pageSize,
            PersonQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new SearchPersonsQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished),
                    searchTerm, page ?? 1, pageSize ?? 20),
                cancellationToken)));

        group.MapGet("/{personId:guid}", async (
            Guid personId, PersonQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetPersonQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), personId),
                cancellationToken)));

        group.MapPost("/", async (
            CreatePersonRequest request, PersonCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new CreatePersonCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            request.BirthName, request.ArtistId,
                            request.BirthDate?.ToInput(), request.BirthPlace,
                            request.DeathDate?.ToInput(), request.DeathPlace,
                            request.Biography, request.SoloArtistName),
                        cancellationToken),
                    successStatusCode: 201));

        group.MapPut("/{personId:guid}", async (
            Guid personId, RenamePersonRequest request,
            PersonCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RenamePersonCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        personId, request.BirthName),
                    cancellationToken)));

        group.MapPut("/{personId:guid}/details", async (
            Guid personId, UpdatePersonDetailsRequest request, PersonCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new UpdatePersonDetailsCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        personId, request.BirthDate?.ToInput(), request.BirthPlace,
                        request.DeathDate?.ToInput(), request.DeathPlace,
                        request.Biography),
                    cancellationToken)));

        group.MapPost("/{personId:guid}/link-artist", async (
            Guid personId, LinkPersonArtistRequest request,
            PersonCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new LinkPersonArtistCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        personId, request.ArtistId),
                    cancellationToken)));

        group.MapPost("/{personId:guid}/replace-artist-link", async (
            Guid personId, LinkPersonArtistRequest request,
            PersonCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new ReplacePersonArtistLinkCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        personId, request.ArtistId),
                    cancellationToken)));

        group.MapPost("/{personId:guid}/unlink-artist", async (
            Guid personId, PersonCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new UnlinkPersonArtistCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), personId),
                    cancellationToken)));

        MapPersonLifecycle(group, "publish",
            (handlers, actor, personId, cancellationToken) => handlers.HandleAsync(
                new PublishPersonCommand(actor, personId), cancellationToken));
        MapPersonLifecycle(group, "archive",
            (handlers, actor, personId, cancellationToken) => handlers.HandleAsync(
                new ArchivePersonCommand(actor, personId), cancellationToken));
        MapPersonLifecycle(group, "republish",
            (handlers, actor, personId, cancellationToken) => handlers.HandleAsync(
                new RepublishPersonCommand(actor, personId), cancellationToken));
        MapPersonLifecycle(group, "restore",
            (handlers, actor, personId, cancellationToken) => handlers.HandleAsync(
                new RestorePersonCommand(actor, personId), cancellationToken));

        group.MapDelete("/{personId:guid}", async (
            Guid personId, PersonCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeletePersonCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), personId),
                    cancellationToken)));

        // Aliases
        group.MapGet("/{personId:guid}/aliases", async (
            Guid personId, AliasQueryHandlers handlers, bool? includeUnpublished, bool? includeDeleted,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListPersonAliasesQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), personId, includeDeleted == true),
                cancellationToken)));

        group.MapPost("/{personId:guid}/aliases", async (
            Guid personId, AddPersonAliasRequest request,
            AliasCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddPersonAliasCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            personId, request.Alias, request.AliasType,
                            request.ValidFrom?.ToInput(), request.ValidTo?.ToInput(),
                            request.Note, request.DisplayOrder,
                            request.OverrideCanonicalCollision),
                        cancellationToken),
                    successStatusCode: 201));

        app.MapGet("/api/catalog/artists/{artistId:guid}/aliases", async (
            Guid artistId, AliasQueryHandlers handlers, bool? includeUnpublished, bool? includeDeleted,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListArtistAliasesQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), artistId, includeDeleted == true),
                cancellationToken)))
            .WithTags("Catalog Artists");

        app.MapPost("/api/catalog/artists/{artistId:guid}/aliases", async (
            Guid artistId, AddArtistAliasRequest request,
            AliasCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddArtistAliasCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            artistId, request.Alias, request.AliasType,
                            request.ValidFrom?.ToInput(), request.ValidTo?.ToInput(),
                            request.Note, request.DisplayOrder,
                            request.OverrideCanonicalCollision),
                        cancellationToken),
                    successStatusCode: 201))
            .WithTags("Catalog Artists");

        var personAliases = app.MapGroup("/api/catalog/person-aliases")
            .WithTags("Catalog Persons");
        personAliases.MapPost("/{aliasId:guid}/restore", async (
            Guid aliasId, AliasCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestorePersonAliasCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), aliasId),
                    cancellationToken)));
        personAliases.MapDelete("/{aliasId:guid}", async (
            Guid aliasId, AliasCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeletePersonAliasCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), aliasId),
                    cancellationToken)));

        var artistAliases = app.MapGroup("/api/catalog/artist-aliases")
            .WithTags("Catalog Artists");
        artistAliases.MapPost("/{aliasId:guid}/restore", async (
            Guid aliasId, AliasCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreArtistAliasCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), aliasId),
                    cancellationToken)));
        artistAliases.MapDelete("/{aliasId:guid}", async (
            Guid aliasId, AliasCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeleteArtistAliasCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), aliasId),
                    cancellationToken)));

        // Activity periods and default roles
        group.MapGet("/{personId:guid}/activity-periods", async (
            Guid personId, PersonActivityQueryHandlers handlers,
            bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext, CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListPersonActivityPeriodsQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), personId),
                cancellationToken)));

        group.MapPost("/{personId:guid}/activity-periods", async (
            Guid personId, AddPersonActivityPeriodRequest request,
            PersonActivityCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddPersonActivityPeriodCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            personId, request.ActivityTypeId,
                            request.StartDate?.ToInput(), request.EndDate?.ToInput(),
                            request.IsOngoing, request.Note),
                        cancellationToken),
                    successStatusCode: 201));

        var periods = app.MapGroup("/api/catalog/person-activity-periods")
            .WithTags("Catalog Persons");
        periods.MapPut("/{periodId:guid}", async (
            Guid periodId, AddPersonActivityPeriodRequest request,
            PersonActivityCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new UpdatePersonActivityPeriodCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), periodId,
                        request.ActivityTypeId,
                        request.StartDate?.ToInput(), request.EndDate?.ToInput(),
                        request.IsOngoing, request.Note),
                    cancellationToken)));
        periods.MapPost("/{periodId:guid}/restore", async (
            Guid periodId, PersonActivityCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestorePersonActivityPeriodCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), periodId),
                    cancellationToken)));
        periods.MapDelete("/{periodId:guid}", async (
            Guid periodId, PersonActivityCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeletePersonActivityPeriodCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), periodId),
                    cancellationToken)));

        group.MapGet("/{personId:guid}/default-roles", async (
            Guid personId, PersonActivityQueryHandlers handlers,
            bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext, CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListPersonDefaultRolesQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), personId),
                cancellationToken)));

        group.MapPost("/{personId:guid}/default-roles", async (
            Guid personId, AddPersonDefaultRoleRequest request,
            PersonActivityCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddPersonDefaultRoleCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            personId, request.RoleId, request.DisplayOrder),
                        cancellationToken),
                    successStatusCode: 201));

        group.MapDelete("/{personId:guid}/default-roles/{roleId:guid}", async (
            Guid personId, Guid roleId, PersonActivityCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RemovePersonDefaultRoleCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        personId, roleId),
                    cancellationToken)));

        // Activity types (administered catalog)
        var types = app.MapGroup("/api/catalog/person-activity-types")
            .WithTags("Catalog Persons");
        types.MapGet("/", async (
            PersonActivityQueryHandlers handlers, bool? includeUnpublished, bool? includeDeleted,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListPersonActivityTypesQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), includeDeleted == true),
                cancellationToken)));
        types.MapPost("/", async (
            CreatePersonActivityTypeRequest request,
            PersonActivityCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new CreatePersonActivityTypeCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            request.Code, request.Name),
                        cancellationToken),
                    successStatusCode: 201));
        types.MapPut("/{activityTypeId:guid}", async (
            Guid activityTypeId, RenamePersonActivityTypeRequest request,
            PersonActivityCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RenamePersonActivityTypeCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        activityTypeId, request.Name),
                    cancellationToken)));
        types.MapPost("/{activityTypeId:guid}/activate", async (
            Guid activityTypeId, PersonActivityCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new ActivatePersonActivityTypeCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        activityTypeId),
                    cancellationToken)));
        types.MapPost("/{activityTypeId:guid}/deactivate", async (
            Guid activityTypeId, PersonActivityCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new DeactivatePersonActivityTypeCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        activityTypeId),
                    cancellationToken)));
        types.MapPost("/{activityTypeId:guid}/restore", async (
            Guid activityTypeId, PersonActivityCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestorePersonActivityTypeCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        activityTypeId),
                    cancellationToken)));
        types.MapDelete("/{activityTypeId:guid}", async (
            Guid activityTypeId, PersonActivityCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeletePersonActivityTypeCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        activityTypeId),
                    cancellationToken)));
    }

    private static void MapPersonLifecycle(
        RouteGroupBuilder group,
        string action,
        Func<PersonCommandHandlers, Rockpedia.Application.Common.ActorContext, Guid,
            CancellationToken,
            Task<Rockpedia.Application.Common.UseCaseResult<PersonResult>>> handle)
    {
        group.MapPost($"/{{personId:guid}}/{action}", async (
            Guid personId, PersonCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handle(
                    handlers,
                    CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                    personId, cancellationToken)));
    }
}
