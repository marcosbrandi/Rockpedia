using Rockpedia.Application.Common;
using Rockpedia.Application.Community;
using Rockpedia.Domain.Community;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record RateTitleRequest(decimal Score);
public sealed record SetCollectionItemRequest(string Status, string? PersonalNote);
public sealed record AddCommentRequest(string TargetType, Guid TargetId, string Body);
public sealed record EditCommentRequest(string Body);
public sealed record SubmitCommentReportRequest(string Reason, string? Explanation);
public sealed record SubmitCatalogInformationReportRequest(
    string TargetType, Guid TargetId, string Reason, string? FieldKey,
    string Explanation, string? SuggestedCorrection, string? Details);
public sealed record RequestReportReconsiderationRequest(string NewEvidence);
public sealed record ReviewCommentReportRequest(
    string Outcome, Guid? DuplicateOfReportId, string? ModerationAction,
    string? ModerationReason, string? ModerationDetails,
    string? ResolutionSummary, string? InternalNote);
public sealed record ReviewCatalogInformationReportRequest(
    string Outcome, Guid? DuplicateOfReportId,
    string? ResolutionSummary, string? InternalNote);
public sealed record ModerateCommentRequest(
    string Reason, string? ReasonDetails);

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
            string? cursor, bool? oldestFirst,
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
                    actor, targetType, targetId, includeHidden ?? false,
                    cursor, oldestFirst ?? false),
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
            Guid commentId, CommunityCommandHandlers commands,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await commands.HandleAsync(
                    new DeleteCommentCommand(
                        await DevelopmentUserActorAsync(
                            commands, httpContext, cancellationToken),
                        commentId),
                    cancellationToken)));

        group.MapPost("/comments/{commentId:guid}/hide", async (
            Guid commentId, ModerateCommentRequest request,
            CommunityReportReviewHandlers reviews, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
        {
            if (!CatalogEndpointSupport.WritesAllowed(environment))
                return Results.NotFound();
            if (!TryParseEnum<CommentModerationReason>(request.Reason, out var reason))
                return Results.Problem(detail: "Unknown moderation reason.", statusCode: 400);
            return CatalogEndpointSupport.ToHttpResult(await reviews.HandleAsync(
                new ModerateCommentCommand(
                    CatalogEndpointSupport.DevelopmentAdmin(httpContext), commentId,
                    CommentModerationActionType.Hide, reason, request.ReasonDetails),
                cancellationToken));
        });

        group.MapPost("/comments/{commentId:guid}/remove", async (
            Guid commentId, ModerateCommentRequest request,
            CommunityReportReviewHandlers reviews, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
        {
            if (!CatalogEndpointSupport.WritesAllowed(environment))
                return Results.NotFound();
            if (!TryParseEnum<CommentModerationReason>(request.Reason, out var reason))
                return Results.Problem(detail: "Unknown moderation reason.", statusCode: 400);
            return CatalogEndpointSupport.ToHttpResult(await reviews.HandleAsync(
                new ModerateCommentCommand(
                    CatalogEndpointSupport.DevelopmentAdmin(httpContext), commentId,
                    CommentModerationActionType.Remove, reason, request.ReasonDetails),
                cancellationToken));
        });

        group.MapPost("/comments/{commentId:guid}/unhide", async (
            Guid commentId, ModerateCommentRequest request,
            CommunityReportReviewHandlers reviews, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
        {
            if (!CatalogEndpointSupport.WritesAllowed(environment))
                return Results.NotFound();
            if (!TryParseEnum<CommentModerationReason>(request.Reason, out var reason))
                return Results.Problem(detail: "Unknown moderation reason.", statusCode: 400);
            return CatalogEndpointSupport.ToHttpResult(await reviews.HandleAsync(
                new ModerateCommentCommand(
                    CatalogEndpointSupport.DevelopmentAdmin(httpContext), commentId,
                    CommentModerationActionType.Restore, reason, request.ReasonDetails),
                cancellationToken));
        });

        group.MapPost("/comments/{commentId:guid}/reports", async (
            Guid commentId, SubmitCommentReportRequest request,
            CommunityReportCommandHandlers reports, CommunityCommandHandlers commands,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            if (!CatalogEndpointSupport.WritesAllowed(environment))
                return Results.NotFound();
            if (!TryParseEnum<CommentReportReason>(request.Reason, out var reason))
                return Results.Problem(detail: "Unknown comment report reason.", statusCode: 400);

            var actor = await DevelopmentUserActorAsync(commands, httpContext, cancellationToken);
            return CatalogEndpointSupport.ToHttpResult(await reports.HandleAsync(
                new SubmitCommentReportCommand(actor, commentId, reason, request.Explanation),
                cancellationToken), successStatusCode: 201);
        }).RequireRateLimiting("community-report-submit");

        group.MapPost("/catalog-reports", async (
            SubmitCatalogInformationReportRequest request,
            CommunityReportCommandHandlers reports, CommunityCommandHandlers commands,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            if (!CatalogEndpointSupport.WritesAllowed(environment))
                return Results.NotFound();
            if (!TryParseEnum<CatalogReportTargetType>(request.TargetType, out var targetType))
                return Results.Problem(detail: "Unknown catalog report target type.", statusCode: 400);
            if (!TryParseEnum<CatalogInformationReportReason>(request.Reason, out var reason))
                return Results.Problem(detail: "Unknown catalog report reason.", statusCode: 400);

            var actor = await DevelopmentUserActorAsync(commands, httpContext, cancellationToken);
            return CatalogEndpointSupport.ToHttpResult(await reports.HandleAsync(
                new SubmitCatalogInformationReportCommand(
                    actor, targetType, request.TargetId, reason, request.FieldKey,
                    request.Explanation, request.SuggestedCorrection, request.Details),
                cancellationToken), successStatusCode: 201);
        }).RequireRateLimiting("community-report-submit");

        group.MapGet("/reports/mine", async (
            string? commentCursor, string? catalogCursor,
            CommunityReportQueryHandlers reports, CommunityCommandHandlers commands,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            if (!CatalogEndpointSupport.WritesAllowed(environment))
                return Results.NotFound();
            var actor = await DevelopmentUserActorAsync(commands, httpContext, cancellationToken);
            return CatalogEndpointSupport.ToHttpResult(await reports.HandleAsync(
                new ListMyCommunityReportsQuery(actor, commentCursor, catalogCursor),
                cancellationToken));
        });

        group.MapPost("/reports/comments/{reportId:guid}/reconsideration", async (
            Guid reportId, RequestReportReconsiderationRequest request,
            CommunityReportCommandHandlers reports, CommunityCommandHandlers commands,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            if (!CatalogEndpointSupport.WritesAllowed(environment))
                return Results.NotFound();
            var actor = await DevelopmentUserActorAsync(commands, httpContext, cancellationToken);
            return CatalogEndpointSupport.ToHttpResult(await reports.HandleAsync(
                new RequestCommentReportReconsiderationCommand(actor, reportId, request.NewEvidence),
                cancellationToken));
        }).RequireRateLimiting("community-report-reconsideration");

        group.MapPost("/reports/catalog/{reportId:guid}/reconsideration", async (
            Guid reportId, RequestReportReconsiderationRequest request,
            CommunityReportCommandHandlers reports, CommunityCommandHandlers commands,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            if (!CatalogEndpointSupport.WritesAllowed(environment))
                return Results.NotFound();
            var actor = await DevelopmentUserActorAsync(commands, httpContext, cancellationToken);
            return CatalogEndpointSupport.ToHttpResult(await reports.HandleAsync(
                new RequestCatalogReportReconsiderationCommand(actor, reportId, request.NewEvidence),
                cancellationToken));
        }).RequireRateLimiting("community-report-reconsideration");

        group.MapGet("/reports/admin", async (
            string? commentStatus, string? catalogStatus, string? targetType,
            bool? reconsiderationOnly, int? limit, string? commentCursor, string? catalogCursor,
            CommunityReportReviewHandlers reviews, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
        {
            if (!CatalogEndpointSupport.WritesAllowed(environment))
                return Results.NotFound();
            CommentReportStatus? parsedCommentStatus = null;
            CatalogInformationReportStatus? parsedCatalogStatus = null;
            CatalogReportTargetType? parsedTargetType = null;
            if (commentStatus is not null)
            {
                if (!TryParseEnum<CommentReportStatus>(commentStatus, out var parsed))
                    return Results.Problem(detail: "Unknown comment report status.", statusCode: 400);
                parsedCommentStatus = parsed;
            }
            if (catalogStatus is not null)
            {
                if (!TryParseEnum<CatalogInformationReportStatus>(catalogStatus, out var parsed))
                    return Results.Problem(detail: "Unknown catalog report status.", statusCode: 400);
                parsedCatalogStatus = parsed;
            }
            if (targetType is not null)
            {
                if (!TryParseEnum<CatalogReportTargetType>(targetType, out var parsed))
                    return Results.Problem(detail: "Unknown catalog report target type.", statusCode: 400);
                parsedTargetType = parsed;
            }

            return CatalogEndpointSupport.ToHttpResult(await reviews.HandleAsync(
                new ListAdminCommunityReportsQuery(
                    CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                    parsedCommentStatus, parsedCatalogStatus, parsedTargetType,
                    reconsiderationOnly ?? false, limit ?? 50, commentCursor, catalogCursor),
                cancellationToken));
        });

        group.MapPost("/reports/admin/comments/{reportId:guid}/review", async (
            Guid reportId, ReviewCommentReportRequest request,
            CommunityReportReviewHandlers reviews, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
        {
            if (!CatalogEndpointSupport.WritesAllowed(environment))
                return Results.NotFound();
            if (!TryParseEnum<CommentReportStatus>(request.Outcome, out var outcome))
                return Results.Problem(detail: "Unknown comment report outcome.", statusCode: 400);
            CommentModerationActionType? action = null;
            CommentModerationReason? reason = null;
            if (request.ModerationAction is not null)
            {
                if (!TryParseEnum<CommentModerationActionType>(request.ModerationAction, out var parsed))
                    return Results.Problem(detail: "Unknown moderation action.", statusCode: 400);
                action = parsed;
            }
            if (request.ModerationReason is not null)
            {
                if (!TryParseEnum<CommentModerationReason>(request.ModerationReason, out var parsed))
                    return Results.Problem(detail: "Unknown moderation reason.", statusCode: 400);
                reason = parsed;
            }

            return CatalogEndpointSupport.ToHttpResult(await reviews.HandleAsync(
                new ReviewCommentReportCommand(
                    CatalogEndpointSupport.DevelopmentAdmin(httpContext), reportId,
                    outcome, request.DuplicateOfReportId, action, reason,
                    request.ModerationDetails, request.ResolutionSummary, request.InternalNote),
                cancellationToken));
        });

        group.MapPost("/reports/admin/catalog/{reportId:guid}/review", async (
            Guid reportId, ReviewCatalogInformationReportRequest request,
            CommunityReportReviewHandlers reviews, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
        {
            if (!CatalogEndpointSupport.WritesAllowed(environment))
                return Results.NotFound();
            if (!TryParseEnum<CatalogInformationReportStatus>(request.Outcome, out var outcome))
                return Results.Problem(detail: "Unknown catalog report outcome.", statusCode: 400);

            return CatalogEndpointSupport.ToHttpResult(await reviews.HandleAsync(
                new ReviewCatalogInformationReportCommand(
                    CatalogEndpointSupport.DevelopmentAdmin(httpContext), reportId,
                    outcome, request.DuplicateOfReportId,
                    request.ResolutionSummary, request.InternalNote),
                cancellationToken));
        });

        group.MapGet("/reports/admin/comments/{reportId:guid}/history", async (
            Guid reportId, string? cursor, int? limit, CommunityReportReviewHandlers reviews,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            if (!CatalogEndpointSupport.WritesAllowed(environment))
                return Results.NotFound();
            return CatalogEndpointSupport.ToHttpResult(await reviews.HandleAsync(
                new GetCommentReportReviewHistoryQuery(
                    CatalogEndpointSupport.DevelopmentAdmin(httpContext), reportId,
                    cursor, limit ?? 20),
                cancellationToken));
        });

        group.MapGet("/reports/admin/catalog/{reportId:guid}/history", async (
            Guid reportId, string? cursor, int? limit, CommunityReportReviewHandlers reviews,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            if (!CatalogEndpointSupport.WritesAllowed(environment))
                return Results.NotFound();
            return CatalogEndpointSupport.ToHttpResult(await reviews.HandleAsync(
                new GetCatalogReportReviewHistoryQuery(
                    CatalogEndpointSupport.DevelopmentAdmin(httpContext), reportId,
                    cursor, limit ?? 20),
                cancellationToken));
        });
    }


    private static bool TryParseEnum<TEnum>(string value, out TEnum parsed)
        where TEnum : struct, Enum =>
        Enum.TryParse(value, ignoreCase: true, out parsed) && Enum.IsDefined(parsed);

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
