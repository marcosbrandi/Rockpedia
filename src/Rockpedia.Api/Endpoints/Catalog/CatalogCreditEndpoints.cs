using Rockpedia.Application.Credits;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record AddLineUpMemberRequest(
    Guid PersonId, PartialDateRequest? StartDate = null,
    PartialDateRequest? EndDate = null);
public sealed record SetLineUpMemberDatesRequest(
    PartialDateRequest? StartDate = null,
    PartialDateRequest? EndDate = null);
public sealed record AddLineUpMemberRoleRequest(Guid RoleId);
public sealed record AddCreditRequest(
    Guid PersonId, Guid RoleId, string? CreditedAs = null,
    string? CreditDetail = null, int? DisplayOrder = null);
public sealed record UpdateCreditRequest(
    string? CreditedAs = null, string? CreditDetail = null,
    int? DisplayOrder = null);

public static class CatalogCreditEndpoints
{
    public static void MapCatalogCreditEndpoints(this WebApplication app)
    {
        // Line-up members
        app.MapGet("/api/catalog/line-ups/{lineUpId:guid}/members", async (
            Guid lineUpId, CreditQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListLineUpMembersQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), lineUpId),
                cancellationToken)))
            .WithTags("Catalog Line-Ups");

        app.MapPost("/api/catalog/line-ups/{lineUpId:guid}/members", async (
            Guid lineUpId, AddLineUpMemberRequest request,
            CreditCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddLineUpMemberCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            lineUpId, request.PersonId,
                            request.StartDate?.ToInput(), request.EndDate?.ToInput()),
                        cancellationToken),
                    successStatusCode: 201))
            .WithTags("Catalog Line-Ups");

        var members = app.MapGroup("/api/catalog/line-up-members")
            .WithTags("Catalog Line-Ups");
        members.MapPut("/{memberId:guid}/dates", async (
            Guid memberId, SetLineUpMemberDatesRequest request,
            CreditCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SetLineUpMemberDatesCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), memberId,
                        request.StartDate?.ToInput(), request.EndDate?.ToInput()),
                    cancellationToken)));
        members.MapPost("/{memberId:guid}/restore", async (
            Guid memberId, CreditCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreLineUpMemberCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), memberId),
                    cancellationToken)));
        members.MapDelete("/{memberId:guid}", async (
            Guid memberId, CreditCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeleteLineUpMemberCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), memberId),
                    cancellationToken)));
        members.MapPost("/{memberId:guid}/roles", async (
            Guid memberId, AddLineUpMemberRoleRequest request,
            CreditCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddLineUpMemberRoleCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            memberId, request.RoleId),
                        cancellationToken),
                    successStatusCode: 201));
        members.MapDelete("/{memberId:guid}/roles/{roleId:guid}", async (
            Guid memberId, Guid roleId, CreditCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RemoveLineUpMemberRoleCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        memberId, roleId),
                    cancellationToken)));

        // Title credits
        app.MapGet("/api/catalog/titles/{titleId:guid}/credits", async (
            Guid titleId, CreditQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListTitleCreditsQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), titleId),
                cancellationToken)))
            .WithTags("Catalog Titles");

        app.MapPost("/api/catalog/titles/{titleId:guid}/credits", async (
            Guid titleId, AddCreditRequest request, CreditCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddTitleCreditCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            titleId, request.PersonId, request.RoleId,
                            request.CreditedAs, request.CreditDetail,
                            request.DisplayOrder),
                        cancellationToken),
                    successStatusCode: 201))
            .WithTags("Catalog Titles");

        var titleCredits = app.MapGroup("/api/catalog/title-credits")
            .WithTags("Catalog Titles");
        titleCredits.MapPut("/{creditId:guid}", async (
            Guid creditId, UpdateCreditRequest request,
            CreditCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new UpdateTitleCreditCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), creditId,
                        request.CreditedAs, request.CreditDetail, request.DisplayOrder),
                    cancellationToken)));
        titleCredits.MapPost("/{creditId:guid}/restore", async (
            Guid creditId, CreditCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreTitleCreditCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), creditId),
                    cancellationToken)));
        titleCredits.MapDelete("/{creditId:guid}", async (
            Guid creditId, CreditCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeleteTitleCreditCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), creditId),
                    cancellationToken)));

        // Song credits
        app.MapGet("/api/catalog/songs/{songId:guid}/credits", async (
            Guid songId, CreditQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListSongCreditsQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), songId),
                cancellationToken)))
            .WithTags("Catalog Songs");

        app.MapPost("/api/catalog/songs/{songId:guid}/credits", async (
            Guid songId, AddCreditRequest request, CreditCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddSongCreditCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            songId, request.PersonId, request.RoleId,
                            request.CreditedAs, request.CreditDetail,
                            request.DisplayOrder),
                        cancellationToken),
                    successStatusCode: 201))
            .WithTags("Catalog Songs");

        var songCredits = app.MapGroup("/api/catalog/song-credits")
            .WithTags("Catalog Songs");
        songCredits.MapPut("/{creditId:guid}", async (
            Guid creditId, UpdateCreditRequest request,
            CreditCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new UpdateSongCreditCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), creditId,
                        request.CreditedAs, request.CreditDetail, request.DisplayOrder),
                    cancellationToken)));
        songCredits.MapPost("/{creditId:guid}/restore", async (
            Guid creditId, CreditCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new RestoreSongCreditCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), creditId),
                    cancellationToken)));
        songCredits.MapDelete("/{creditId:guid}", async (
            Guid creditId, CreditCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new SoftDeleteSongCreditCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext), creditId),
                    cancellationToken)));
    }
}
