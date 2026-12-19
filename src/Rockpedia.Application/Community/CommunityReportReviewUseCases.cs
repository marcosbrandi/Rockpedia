using System.Globalization;
using System.Text;
using System.Text.Json;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Community;

namespace Rockpedia.Application.Community;

public sealed record ReviewCommentReportCommand(
    ActorContext Actor,
    Guid ReportId,
    CommentReportStatus Outcome,
    Guid? DuplicateOfReportId,
    CommentModerationActionType? ModerationAction,
    CommentModerationReason? ModerationReason,
    string? ModerationDetails,
    string? ResolutionSummary,
    string? InternalNote);

public sealed record ReviewCatalogInformationReportCommand(
    ActorContext Actor,
    Guid ReportId,
    CatalogInformationReportStatus Outcome,
    Guid? DuplicateOfReportId,
    string? ResolutionSummary,
    string? InternalNote);

public sealed record ListAdminCommunityReportsQuery(
    ActorContext Actor,
    CommentReportStatus? CommentStatus,
    CatalogInformationReportStatus? CatalogStatus,
    CatalogReportTargetType? CatalogTargetType,
    bool ReconsiderationOnly,
    int Limit = 50,
    string? CommentCursor = null,
    string? CatalogCursor = null);

public sealed record AdminCommentReportRow(
    Guid Id, Guid ReporterUserId, Guid CommentId, string Reason,
    string? Explanation, string Status, string? ResolutionSummary,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? ReconsiderationRequestedAt, string? ReconsiderationEvidence)
{
    public static AdminCommentReportRow From(CommentReport report) => new(
        report.Id, report.ReporterUserId, report.CommentId, report.Reason.ToString(),
        report.Explanation, report.Status.ToStorageValue(), report.ResolutionSummary,
        report.CreatedAt, report.UpdatedAt, report.ReconsiderationRequestedAt,
        report.ReconsiderationEvidence);
}

public sealed record AdminCatalogInformationReportRow(
    Guid Id, Guid ReporterUserId, string TargetType, Guid TargetId, string Reason,
    string? FieldKey, string Explanation, string? SuggestedCorrection, string? Details,
    string Status, string? ResolutionSummary, DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt, DateTimeOffset? ReconsiderationRequestedAt,
    string? ReconsiderationEvidence)
{
    public static AdminCatalogInformationReportRow From(CatalogInformationReport report) => new(
        report.Id, report.ReporterUserId, report.TargetType.ToString(), report.TargetId,
        report.Reason.ToString(), report.FieldKey, report.Explanation,
        report.SuggestedCorrection, report.Details, report.Status.ToStorageValue(),
        report.ResolutionSummary, report.CreatedAt, report.UpdatedAt,
        report.ReconsiderationRequestedAt, report.ReconsiderationEvidence);
}

public sealed record GetCommentReportReviewHistoryQuery(
    ActorContext Actor, Guid ReportId, string? Cursor = null, int Limit = 20);
public sealed record GetCatalogReportReviewHistoryQuery(
    ActorContext Actor, Guid ReportId, string? Cursor = null, int Limit = 20);

public sealed record AdminCommentReportReviewHistoryPage(
    IReadOnlyList<AdminCommentReportReviewHistoryRow> Items, string? NextCursor, bool HasMore);
public sealed record AdminCatalogReportReviewHistoryPage(
    IReadOnlyList<AdminCatalogReportReviewHistoryRow> Items, string? NextCursor, bool HasMore);

internal static class AdminQueueCursor
{
    public static string Encode(ICursorProtector protector, string kind, string actorId, string context, DateTimeOffset createdAt, Guid id)
    {
        var payload = $"v1|{kind}|{Token(actorId)}|{Token(context)}|{createdAt.UtcTicks.ToString(CultureInfo.InvariantCulture)}|{id:D}";
        return protector.Protect("community-admin-queue-v1", payload);
    }
    public static bool TryDecode(ICursorProtector protector, string? cursor, string kind, string actorId, string context, out DateTimeOffset? createdAt, out Guid? id)
    {
        createdAt = null; id = null;
        if (string.IsNullOrWhiteSpace(cursor)) return true;
        if (cursor.Length > 2048) return false;
        try {
            if (!protector.TryUnprotect("community-admin-queue-v1", cursor, out var payload)) return false;
            var parts = payload.Split('|');
            if (parts.Length != 6 || parts[0] != "v1" || parts[1] != kind || Decode(parts[2]) != actorId || Decode(parts[3]) != context || !long.TryParse(parts[4], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks) || ticks < DateTimeOffset.MinValue.UtcTicks || ticks > DateTimeOffset.MaxValue.UtcTicks || !Guid.TryParse(parts[5], out var cursorId)) return false;
            createdAt = new DateTimeOffset(ticks, TimeSpan.Zero); id = cursorId; return true;
        } catch (FormatException) { return false; } catch (ArgumentException) { return false; }
    }
    private static string Token(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    private static string Decode(string value)
    {
        var normalized = value.Replace('-', '+').Replace('_', '/');
        normalized = normalized.PadRight(normalized.Length + (4 - normalized.Length % 4) % 4, '=');
        return Encoding.UTF8.GetString(Convert.FromBase64String(normalized));
    }

}

internal static class AdminReviewHistoryCursor
{
    public static string Encode(
        ICursorProtector protector, string kind, Guid reportId, string actorId, DateTimeOffset createdAt, Guid id)
    {
        var actorToken = Convert.ToBase64String(Encoding.UTF8.GetBytes(actorId))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var payload = $"v1|{kind}|{reportId:D}|{actorToken}|{createdAt.UtcTicks.ToString(CultureInfo.InvariantCulture)}|{id:D}";
        return protector.Protect("community-admin-review-history-v1", payload);
    }

    public static bool TryDecode(
        ICursorProtector protector, string? cursor, string kind, Guid reportId, string actorId,
        out DateTimeOffset? createdAt, out Guid? id)
    {
        createdAt = null;
        id = null;
        if (string.IsNullOrWhiteSpace(cursor)) return true;
        if (cursor.Length > 1024) return false;
        try
        {
            if (!protector.TryUnprotect("community-admin-review-history-v1", cursor, out var payload))
                return false;
            var parts = payload.Split('|');
            if (parts.Length != 6 || parts[0] != "v1" || parts[1] != kind ||
                !Guid.TryParse(parts[2], out var cursorReportId) || cursorReportId != reportId)
                return false;
            var actorNormalized = parts[3].Replace('-', '+').Replace('_', '/');
            actorNormalized = actorNormalized.PadRight(
                actorNormalized.Length + (4 - actorNormalized.Length % 4) % 4, '=');
            var cursorActorId = Encoding.UTF8.GetString(Convert.FromBase64String(actorNormalized));
            if (!string.Equals(cursorActorId, actorId, StringComparison.Ordinal) ||
                !long.TryParse(parts[4], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks) ||
                ticks < DateTimeOffset.MinValue.UtcTicks || ticks > DateTimeOffset.MaxValue.UtcTicks ||
                !Guid.TryParse(parts[5], out var cursorId))
                return false;
            createdAt = new DateTimeOffset(ticks, TimeSpan.Zero);
            id = cursorId;
            return true;
        }
        catch (FormatException) { return false; }
        catch (ArgumentException) { return false; }
    }
}

public sealed record AdminCommentReportReviewHistoryRow(
    Guid Id, string FromStatus, string ToStatus, string ActorId,
    string? ResolutionSummary, string? InternalNote, DateTimeOffset CreatedAt)
{
    public static AdminCommentReportReviewHistoryRow From(CommentReportReviewAction action) => new(
        action.Id, action.FromStatus.ToStorageValue(), action.ToStatus.ToStorageValue(),
        action.ActorId, action.ResolutionSummary, action.InternalNote, action.CreatedAt);
}

public sealed record AdminCatalogReportReviewHistoryRow(
    Guid Id, string FromStatus, string ToStatus, string ActorId,
    string? ResolutionSummary, string? InternalNote, DateTimeOffset CreatedAt)
{
    public static AdminCatalogReportReviewHistoryRow From(CatalogInformationReportReviewAction action) => new(
        action.Id, action.FromStatus.ToStorageValue(), action.ToStatus.ToStorageValue(),
        action.ActorId, action.ResolutionSummary, action.InternalNote, action.CreatedAt);
}

public sealed record AdminCommunityReportsResult(
    IReadOnlyList<AdminCommentReportRow> CommentReports,
    string? NextCommentCursor,
    bool HasMoreCommentReports,
    IReadOnlyList<AdminCatalogInformationReportRow> CatalogReports,
    string? NextCatalogCursor,
    bool HasMoreCatalogReports);

/// <summary>
/// Persistence boundary for administrator report review. All methods return
/// tracked aggregates for mutation; queue reads are bounded and oldest-first.
/// </summary>
public interface ICommunityReportReviewStore
{
    Task<CommentReport?> FindCommentReportForReviewAsync(Guid reportId, CancellationToken cancellationToken);
    Task<CatalogInformationReport?> FindCatalogReportForReviewAsync(Guid reportId, CancellationToken cancellationToken);
    Task<Comment?> FindCommentForModerationAsync(Guid commentId, CancellationToken cancellationToken);
    Task<CommunityReportPageRows<CommentReport>> ListCommentReportsForReviewPageAsync(
        CommentReportStatus? status, bool reconsiderationOnly, DateTimeOffset? cursorCreatedAt,
        Guid? cursorId, int pageSize, CancellationToken cancellationToken);
    Task<CommunityReportPageRows<CatalogInformationReport>> ListCatalogReportsForReviewPageAsync(
        CatalogInformationReportStatus? status, CatalogReportTargetType? targetType,
        bool reconsiderationOnly, DateTimeOffset? cursorCreatedAt, Guid? cursorId,
        int pageSize, CancellationToken cancellationToken);
    void AddModerationAction(CommentModerationAction action);
    void AddCommentReviewAction(CommentReportReviewAction action);
    void AddCatalogReviewAction(CatalogInformationReportReviewAction action);
    Task<CommunityReportPageRows<CommentReportReviewAction>> ListCommentReviewHistoryPageAsync(
        Guid reportId, DateTimeOffset? cursorCreatedAt, Guid? cursorId, int pageSize,
        CancellationToken cancellationToken);
    Task<CommunityReportPageRows<CatalogInformationReportReviewAction>> ListCatalogReviewHistoryPageAsync(
        Guid reportId, DateTimeOffset? cursorCreatedAt, Guid? cursorId, int pageSize,
        CancellationToken cancellationToken);
}

public sealed record ModerateCommentCommand(
    ActorContext Actor,
    Guid CommentId,
    CommentModerationActionType Action,
    CommentModerationReason Reason,
    string? ReasonDetails);

public sealed record ModeratedCommentResult(
    Guid CommentId, string ModerationState, Guid ModerationActionId,
    string Action, string Reason, DateTimeOffset CreatedAt);

public sealed class CommunityReportReviewHandlers(
    ICommunityReportReviewStore store,
    ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ICursorProtector cursorProtector)
{
    public async Task<UseCaseResult<AdminCommentReportReviewHistoryPage>> HandleAsync(
        GetCommentReportReviewHistoryQuery query, CancellationToken cancellationToken)
    {
        if (!query.Actor.IsAdmin)
            return UseCaseResult<AdminCommentReportReviewHistoryPage>.Forbidden(
                "Administrator access is required.");
        if (query.Limit is < 1 or > 100)
            return UseCaseResult<AdminCommentReportReviewHistoryPage>.ValidationFailed(
                "Limit must be between 1 and 100.");
        if (!AdminReviewHistoryCursor.TryDecode(
                cursorProtector, query.Cursor, "comment", query.ReportId, query.Actor.ActorId,
                out var cursorCreatedAt, out var cursorId))
            return UseCaseResult<AdminCommentReportReviewHistoryPage>.ValidationFailed(
                "The review-history cursor is invalid for this administrator, report or history type.");
        if (await store.FindCommentReportForReviewAsync(query.ReportId, cancellationToken) is null)
            return UseCaseResult<AdminCommentReportReviewHistoryPage>.NotFound(
                "Comment report not found.");
        var page = await store.ListCommentReviewHistoryPageAsync(
            query.ReportId, cursorCreatedAt, cursorId, query.Limit, cancellationToken);
        var items = page.Items.Select(AdminCommentReportReviewHistoryRow.From).ToArray();
        var next = page.HasMore && page.Items.Count > 0
            ? AdminReviewHistoryCursor.Encode(cursorProtector, "comment", query.ReportId, query.Actor.ActorId,
                page.Items[^1].CreatedAt, page.Items[^1].Id)
            : null;
        return UseCaseResult<AdminCommentReportReviewHistoryPage>.Success(
            new AdminCommentReportReviewHistoryPage(items, next, page.HasMore));
    }

    public async Task<UseCaseResult<AdminCatalogReportReviewHistoryPage>> HandleAsync(
        GetCatalogReportReviewHistoryQuery query, CancellationToken cancellationToken)
    {
        if (!query.Actor.IsAdmin)
            return UseCaseResult<AdminCatalogReportReviewHistoryPage>.Forbidden(
                "Administrator access is required.");
        if (query.Limit is < 1 or > 100)
            return UseCaseResult<AdminCatalogReportReviewHistoryPage>.ValidationFailed(
                "Limit must be between 1 and 100.");
        if (!AdminReviewHistoryCursor.TryDecode(
                cursorProtector, query.Cursor, "catalog", query.ReportId, query.Actor.ActorId,
                out var cursorCreatedAt, out var cursorId))
            return UseCaseResult<AdminCatalogReportReviewHistoryPage>.ValidationFailed(
                "The review-history cursor is invalid for this administrator, report or history type.");
        if (await store.FindCatalogReportForReviewAsync(query.ReportId, cancellationToken) is null)
            return UseCaseResult<AdminCatalogReportReviewHistoryPage>.NotFound(
                "Catalog report not found.");
        var page = await store.ListCatalogReviewHistoryPageAsync(
            query.ReportId, cursorCreatedAt, cursorId, query.Limit, cancellationToken);
        var items = page.Items.Select(AdminCatalogReportReviewHistoryRow.From).ToArray();
        var next = page.HasMore && page.Items.Count > 0
            ? AdminReviewHistoryCursor.Encode(cursorProtector, "catalog", query.ReportId, query.Actor.ActorId,
                page.Items[^1].CreatedAt, page.Items[^1].Id)
            : null;
        return UseCaseResult<AdminCatalogReportReviewHistoryPage>.Success(
            new AdminCatalogReportReviewHistoryPage(items, next, page.HasMore));
    }

    public async Task<UseCaseResult<ModeratedCommentResult>> HandleAsync(
        ModerateCommentCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
            return UseCaseResult<ModeratedCommentResult>.Forbidden("Administrator access is required.");

        var comment = await store.FindCommentForModerationAsync(command.CommentId, cancellationToken);
        if (comment is null || comment.IsDeleted)
            return UseCaseResult<ModeratedCommentResult>.NotFound("Comment not found.");

        var now = timeProvider.GetUtcNow();
        var before = JsonSerializer.Serialize(new
        {
            comment.Id,
            moderationState = comment.ModerationState.ToString(),
        });
        try
        {
            ApplyModeration(comment, command.Action, now);
            var action = CommentModerationAction.Create(
                comment.Id, command.Action, command.Reason,
                command.Actor.ActorId, command.ReasonDetails, now);
            store.AddModerationAction(action);
            var after = JsonSerializer.Serialize(new
            {
                comment.Id,
                moderationState = comment.ModerationState.ToString(),
                moderationActionId = action.Id,
                action = action.Action.ToString(),
                reason = action.Reason.ToString(),
            });
            return await CatalogUseCaseSupport.CommitAsync(
                unitOfWork, command.Actor, now, nameof(CommentModerationAction),
                action.Id, command.Action.ToString().ToLowerInvariant(),
                before, after,
                () => new ModeratedCommentResult(
                    comment.Id, comment.ModerationState.ToString(), action.Id,
                    action.Action.ToString(), action.Reason.ToString(), action.CreatedAt),
                cancellationToken);
        }
        catch (DomainException exception)
        {
            return UseCaseResult<ModeratedCommentResult>.ValidationFailed(exception.Message);
        }
    }

    public async Task<UseCaseResult<AdminCommunityReportsResult>> HandleAsync(
        ListAdminCommunityReportsQuery query, CancellationToken cancellationToken)
    {
        if (!query.Actor.IsAdmin)
            return UseCaseResult<AdminCommunityReportsResult>.Forbidden("Administrator access is required.");
        if (query.Limit is < 1 or > 100)
            return UseCaseResult<AdminCommunityReportsResult>.ValidationFailed("Limit must be between 1 and 100.");

        var commentContext = $"{query.CommentStatus?.ToStorageValue() ?? "default"}|{query.ReconsiderationOnly}";
        var catalogContext = $"{query.CatalogStatus?.ToStorageValue() ?? "default"}|{query.CatalogTargetType?.ToString() ?? "all"}|{query.ReconsiderationOnly}";
        if (!AdminQueueCursor.TryDecode(cursorProtector, query.CommentCursor, "comments", query.Actor.ActorId, commentContext, out var commentAt, out var commentId) ||
            !AdminQueueCursor.TryDecode(cursorProtector, query.CatalogCursor, "catalog", query.Actor.ActorId, catalogContext, out var catalogAt, out var catalogId))
            return UseCaseResult<AdminCommunityReportsResult>.ValidationFailed("The queue cursor is invalid for this administrator, queue or filter context.");
        var comments = await store.ListCommentReportsForReviewPageAsync(query.CommentStatus, query.ReconsiderationOnly, commentAt, commentId, query.Limit, cancellationToken);
        var catalog = await store.ListCatalogReportsForReviewPageAsync(query.CatalogStatus, query.CatalogTargetType, query.ReconsiderationOnly, catalogAt, catalogId, query.Limit, cancellationToken);
        var nextComment = comments.HasMore && comments.Items.Count > 0 ? AdminQueueCursor.Encode(cursorProtector, "comments", query.Actor.ActorId, commentContext, comments.Items[^1].CreatedAt, comments.Items[^1].Id) : null;
        var nextCatalog = catalog.HasMore && catalog.Items.Count > 0 ? AdminQueueCursor.Encode(cursorProtector, "catalog", query.Actor.ActorId, catalogContext, catalog.Items[^1].CreatedAt, catalog.Items[^1].Id) : null;
        return UseCaseResult<AdminCommunityReportsResult>.Success(new(comments.Items.Select(AdminCommentReportRow.From).ToArray(), nextComment, comments.HasMore, catalog.Items.Select(AdminCatalogInformationReportRow.From).ToArray(), nextCatalog, catalog.HasMore));
    }

    public async Task<UseCaseResult<AdminCommentReportRow>> HandleAsync(
        ReviewCommentReportCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
            return UseCaseResult<AdminCommentReportRow>.Forbidden("Administrator access is required.");

        var report = await store.FindCommentReportForReviewAsync(command.ReportId, cancellationToken);
        if (report is null)
            return UseCaseResult<AdminCommentReportRow>.NotFound("Comment report not found.");

        var from = report.Status;
        var now = timeProvider.GetUtcNow();
        CommentModerationAction? moderationAction = null;
        try
        {
            switch (command.Outcome)
            {
                case CommentReportStatus.UnderReview:
                    report.StartReview(now);
                    break;
                case CommentReportStatus.ActionTaken:
                {
                    if (command.ModerationAction is not { } actionType ||
                        command.ModerationReason is not { } reason)
                        return UseCaseResult<AdminCommentReportRow>.ValidationFailed(
                            "ActionTaken requires an explicit moderation action and reason.");
                    var comment = await store.FindCommentForModerationAsync(report.CommentId, cancellationToken);
                    if (comment is null || comment.IsDeleted)
                        return UseCaseResult<AdminCommentReportRow>.NotFound(
                            "The reported comment is no longer available for moderation.");
                    ApplyModeration(comment, actionType, now);
                    moderationAction = CommentModerationAction.Create(
                        comment.Id, actionType, reason, command.Actor.ActorId,
                        command.ModerationDetails, now);
                    report.ResolveActionTaken(
                        moderationAction.Id, command.ResolutionSummary ?? string.Empty, now);
                    store.AddModerationAction(moderationAction);
                    break;
                }
                case CommentReportStatus.NoAction:
                    RejectUnexpectedModeration(command);
                    report.ResolveNoAction(command.ResolutionSummary ?? string.Empty, now);
                    break;
                case CommentReportStatus.Duplicate:
                {
                    RejectUnexpectedModeration(command);
                    if (command.DuplicateOfReportId is not { } primaryId)
                        return UseCaseResult<AdminCommentReportRow>.ValidationFailed(
                            "A duplicate report must reference its primary report.");
                    var primary = await store.FindCommentReportForReviewAsync(primaryId, cancellationToken);
                    if (primary is null || primary.CommentId != report.CommentId ||
                        primary.Id == report.Id || primary.Status == CommentReportStatus.Duplicate)
                        return UseCaseResult<AdminCommentReportRow>.ValidationFailed(
                            "The primary report must be another report for the same comment.");
                    report.MarkDuplicate(primaryId, now);
                    break;
                }
                case CommentReportStatus.Closed:
                    RejectUnexpectedModeration(command);
                    report.Close(command.ResolutionSummary, now);
                    break;
                default:
                    return UseCaseResult<AdminCommentReportRow>.ValidationFailed(
                        "The selected comment report outcome is not supported.");
            }

            var history = CommentReportReviewAction.Create(
                report.Id, from, report.Status, command.Actor.ActorId,
                report.ResolutionSummary, command.InternalNote, now);
            store.AddCommentReviewAction(history);
        }
        catch (DomainException exception)
        {
            return UseCaseResult<AdminCommentReportRow>.ValidationFailed(exception.Message);
        }

        var after = JsonSerializer.Serialize(new
        {
            report.Id, fromStatus = from.ToStorageValue(),
            toStatus = report.Status.ToStorageValue(),
            moderationActionId = moderationAction?.Id ?? report.ModerationActionId,
            duplicateOfReportId = report.DuplicateOfReportId,
        });
        var before = JsonSerializer.Serialize(new { report.Id, status = from.ToStorageValue() });
        var committed = await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(CommentReport), report.Id,
            "review", before, after, () => AdminCommentReportRow.From(report), cancellationToken);
        return committed;
    }

    public async Task<UseCaseResult<AdminCatalogInformationReportRow>> HandleAsync(
        ReviewCatalogInformationReportCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
            return UseCaseResult<AdminCatalogInformationReportRow>.Forbidden(
                "Administrator access is required.");

        var report = await store.FindCatalogReportForReviewAsync(command.ReportId, cancellationToken);
        if (report is null)
            return UseCaseResult<AdminCatalogInformationReportRow>.NotFound(
                "Catalog information report not found.");

        var from = report.Status;
        var now = timeProvider.GetUtcNow();
        try
        {
            switch (command.Outcome)
            {
                case CatalogInformationReportStatus.UnderReview:
                    report.StartReview(now);
                    break;
                case CatalogInformationReportStatus.AcceptedForCorrection:
                    report.AcceptForCorrection(command.ResolutionSummary ?? string.Empty, now);
                    break;
                case CatalogInformationReportStatus.NotSubstantiated:
                case CatalogInformationReportStatus.UnableToVerify:
                case CatalogInformationReportStatus.OutOfScope:
                case CatalogInformationReportStatus.Closed:
                    report.Resolve(command.Outcome, command.ResolutionSummary, now);
                    break;
                case CatalogInformationReportStatus.Duplicate:
                {
                    if (command.DuplicateOfReportId is not { } primaryId)
                        return UseCaseResult<AdminCatalogInformationReportRow>.ValidationFailed(
                            "A duplicate report must reference its primary report.");
                    var primary = await store.FindCatalogReportForReviewAsync(primaryId, cancellationToken);
                    if (primary is null || primary.Id == report.Id ||
                        primary.TargetType != report.TargetType || primary.TargetId != report.TargetId ||
                        primary.Status == CatalogInformationReportStatus.Duplicate)
                        return UseCaseResult<AdminCatalogInformationReportRow>.ValidationFailed(
                            "The primary report must be another report about the same catalog record.");
                    report.MarkDuplicate(primaryId, now);
                    break;
                }
                default:
                    return UseCaseResult<AdminCatalogInformationReportRow>.ValidationFailed(
                        "The selected catalog report outcome is not supported here. Corrected requires a completed catalog edit.");
            }

            var history = CatalogInformationReportReviewAction.Create(
                report.Id, from, report.Status, command.Actor.ActorId,
                report.ResolutionSummary, command.InternalNote, now);
            store.AddCatalogReviewAction(history);
        }
        catch (DomainException exception)
        {
            return UseCaseResult<AdminCatalogInformationReportRow>.ValidationFailed(exception.Message);
        }

        var before = JsonSerializer.Serialize(new { report.Id, status = from.ToStorageValue() });
        var after = JsonSerializer.Serialize(new
        {
            report.Id, fromStatus = from.ToStorageValue(),
            toStatus = report.Status.ToStorageValue(),
            duplicateOfReportId = report.DuplicateOfReportId,
            catalogEditAuditEventId = report.CatalogEditAuditEventId,
        });
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(CatalogInformationReport), report.Id,
            "review", before, after, () => AdminCatalogInformationReportRow.From(report),
            cancellationToken);
    }

    private static void ApplyModeration(
        Comment comment, CommentModerationActionType action, DateTimeOffset now)
    {
        switch (action)
        {
            case CommentModerationActionType.Hide: comment.Hide(now); break;
            case CommentModerationActionType.Remove: comment.Remove(now); break;
            case CommentModerationActionType.Restore: comment.Unhide(now); break;
            default: throw new DomainException("Unknown moderation action.");
        }
    }

    private static void RejectUnexpectedModeration(ReviewCommentReportCommand command)
    {
        if (command.ModerationAction is not null || command.ModerationReason is not null ||
            !string.IsNullOrWhiteSpace(command.ModerationDetails))
            throw new DomainException("A moderation action can only accompany ActionTaken.");
    }
}
