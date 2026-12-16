using Rockpedia.Application.Common;
using Rockpedia.Application.Community;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record RateTitleRequest(decimal Score);
public sealed record SetCollectionItemRequest(string Status, string? PersonalNote);
public sealed record AddCommentRequest(string TargetType, Guid TargetId, string Body);
public sealed record EditCommentRequest(string Body);

/// <summary>
/// Community endpoints (rating/collection/comments), under
/// /api/community because these are user resources, not shared catalog
/// records. Public reads (rating summary, ranking, visible comments)
/// run as Visitor. Writes and private collection reads only work in
/// Development with the development local user, failing closed with 404
/// elsewhere, exactly like catalog writes, until Auth-Gateway login
/// provides the real local user. Comment moderation runs as the
/// development Admin actor in Development.
/// </summary>
public static class CommunityEndpoints
{
    private const string DevelopmentIssuer = "https://development.rockpedia.local";
    private const string DevelopmentSubject = "development-user";
    private const string DevelopmentDisplayName = "Development user";

    public static void MapCommunityEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/community").WithTags("Community");

        group.MapGet("/songs/{songId:guid}/rating-summary", async (
            Guid songId, CommunityQueryHandlers queries, CommunityCommandHandlers commands,
            IHostEnvironment environment, HttpContext httpContext, CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await queries.HandleAsync(
                new GetSongRatingSummaryQuery(
                    await ReadActorAsync(commands, environment, httpContext, cancellationToken), songId),
                cancellationToken)));

        group.MapPut("/songs/{songId:guid}/rating", async (
            Guid songId, RateTitleRequest request, CommunityCommandHandlers commands,
            IHostEnvironment environment, HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await commands.HandleAsync(
                    new RateSongCommand(
                        await DevelopmentUserActorAsync(commands, httpContext, cancellationToken),
                        songId, request.Score), cancellationToken)));

        group.MapDelete("/songs/{songId:guid}/rating", async (
            Guid songId, CommunityCommandHandlers commands, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await commands.HandleAsync(
                    new RemoveSongRatingCommand(
                        await DevelopmentUserActorAsync(commands, httpContext, cancellationToken),
                        songId), cancellationToken)));

        group.MapGet("/titles/{titleId:guid}/rating-summary", async (
            Guid titleId, CommunityQueryHandlers queries,
            CommunityCommandHandlers commands, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await queries.HandleAsync(
                new GetTitleRatingSummaryQuery(
                    await ReadActorAsync(
                        commands, environment, httpContext, cancellationToken),
                    titleId),
                cancellationToken)));

        group.MapPut("/titles/{titleId:guid}/rating", async (
            Guid titleId, RateTitleRequest request,
            CommunityCommandHandlers commands, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await commands.HandleAsync(
                    new RateTitleCommand(
                        await DevelopmentUserActorAsync(
                            commands, httpContext, cancellationToken),
                        titleId, request.Score),
                    cancellationToken)));

        group.MapDelete("/titles/{titleId:guid}/rating", async (
            Guid titleId, CommunityCommandHandlers commands,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await commands.HandleAsync(
                    new RemoveTitleRatingCommand(
                        await DevelopmentUserActorAsync(
                            commands, httpContext, cancellationToken),
                        titleId),
                    cancellationToken)));

        group.MapGet("/ranking", async (
            int? minVotes, int? limit, CommunityQueryHandlers queries,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await queries.HandleAsync(
                new GetRankingQuery(minVotes ?? 1, limit ?? 50), cancellationToken)));

        group.MapGet("/collection", async (
            CommunityQueryHandlers queries, CommunityCommandHandlers commands,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await queries.HandleAsync(
                    new GetMyCollectionQuery(
                        await DevelopmentUserActorAsync(
                            commands, httpContext, cancellationToken)),
                    cancellationToken)));

        group.MapGet("/collection/titles/{titleId:guid}", async (
            Guid titleId, CommunityQueryHandlers queries,
            CommunityCommandHandlers commands, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await queries.HandleAsync(
                    new GetMyCollectionItemQuery(
                        await DevelopmentUserActorAsync(
                            commands, httpContext, cancellationToken),
                        titleId),
                    cancellationToken)));

        group.MapPut("/collection/titles/{titleId:guid}", async (
            Guid titleId, SetCollectionItemRequest request,
            CommunityCommandHandlers commands, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await commands.HandleAsync(
                    new SetCollectionItemCommand(
                        await DevelopmentUserActorAsync(
                            commands, httpContext, cancellationToken),
                        titleId, request.Status, request.PersonalNote),
                    cancellationToken)));

        group.MapDelete("/collection/titles/{titleId:guid}", async (
            Guid titleId, CommunityCommandHandlers commands,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await commands.HandleAsync(
                    new RemoveCollectionItemCommand(
                        await DevelopmentUserActorAsync(
                            commands, httpContext, cancellationToken),
                        titleId),
                    cancellationToken)));

        group.MapGet("/comments", async (
            string targetType, Guid targetId, bool? includeHidden,
            CommunityQueryHandlers queries, CommunityCommandHandlers commands,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var actor = await ReadActorAsync(
                commands, environment, httpContext, cancellationToken);
            if (includeHidden == true && environment.IsDevelopment())
            {
                // Moderation view: Development Admin sees hidden comments.
                actor = CatalogEndpointSupport.DevelopmentAdmin(httpContext);
            }

            return CatalogEndpointSupport.ToHttpResult(await queries.HandleAsync(
                new ListCommentsQuery(
                    actor, targetType, targetId, includeHidden ?? false),
                cancellationToken));
        });

        group.MapPost("/comments", async (
            AddCommentRequest request, CommunityCommandHandlers commands,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await commands.HandleAsync(
                        new AddCommentCommand(
                            await DevelopmentUserActorAsync(
                                commands, httpContext, cancellationToken),
                            request.TargetType, request.TargetId, request.Body),
                        cancellationToken),
                    successStatusCode: 201));

        group.MapPut("/comments/{commentId:guid}", async (
            Guid commentId, EditCommentRequest request,
            CommunityCommandHandlers commands, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await commands.HandleAsync(
                    new EditCommentCommand(
                        await DevelopmentUserActorAsync(
                            commands, httpContext, cancellationToken),
                        commentId, request.Body),
                    cancellationToken)));

        group.MapDelete("/comments/{commentId:guid}", async (
            Guid commentId, bool? asAdmin, CommunityCommandHandlers commands,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await commands.HandleAsync(
                    new DeleteCommentCommand(
                        asAdmin == true
                            ? CatalogEndpointSupport.DevelopmentAdmin(httpContext)
                            : await DevelopmentUserActorAsync(
                                commands, httpContext, cancellationToken),
                        commentId),
                    cancellationToken)));

        group.MapPost("/comments/{commentId:guid}/hide", async (
            Guid commentId, CommunityCommandHandlers commands,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await commands.HandleAsync(
                    new HideCommentCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        commentId),
                    cancellationToken)));

        group.MapPost("/comments/{commentId:guid}/unhide", async (
            Guid commentId, CommunityCommandHandlers commands,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await commands.HandleAsync(
                    new UnhideCommentCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        commentId),
                    cancellationToken)));
    }

    /// <summary>Public reads run as Visitor; in Development they run as
    /// the development local user so "my score" and "my comments" work.</summary>
    private static async Task<ActorContext> ReadActorAsync(
        CommunityCommandHandlers commands, IHostEnvironment environment,
        HttpContext httpContext, CancellationToken cancellationToken) =>
        environment.IsDevelopment()
            ? await DevelopmentUserActorAsync(commands, httpContext, cancellationToken)
            : CatalogEndpointSupport.Visitor(httpContext);

    private static async Task<ActorContext> DevelopmentUserActorAsync(
        CommunityCommandHandlers commands, HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await commands.HandleAsync(
            new GetOrCreateLocalUserCommand(
                CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                DevelopmentIssuer, DevelopmentSubject, DevelopmentDisplayName),
            cancellationToken);
        if (!result.IsSuccess || result.Value is null)
        {
            throw new InvalidOperationException(
                "The development local user could not be provisioned.");
        }

        var correlationId = Guid.CreateVersion7();
        return ActorContext.User(
            result.Value.Id, DevelopmentSubject, correlationId);
    }
}
