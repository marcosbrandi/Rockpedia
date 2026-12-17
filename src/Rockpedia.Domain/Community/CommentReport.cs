using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Community;

public enum CommentReportReason
{
    SpamOrAdvertising,
    HarassmentOrAbuse,
    HateOrDiscrimination,
    PersonalOrSensitiveInformation,
    OffTopicOrDisruptive,
    CopyrightOrAttribution,
    Other,
}

public enum CommentReportStatus
{
    Submitted,
    UnderReview,
    ActionTaken,
    NoAction,
    Duplicate,
    Closed,
}

public static class CommentReportStatusExtensions
{
    public static string ToStorageValue(this CommentReportStatus status) => status switch
    {
        CommentReportStatus.Submitted => "submitted",
        CommentReportStatus.UnderReview => "under_review",
        CommentReportStatus.ActionTaken => "action_taken",
        CommentReportStatus.NoAction => "no_action",
        CommentReportStatus.Duplicate => "duplicate",
        CommentReportStatus.Closed => "closed",
        _ => throw new DomainException($"Unknown comment report status '{status}'."),
    };
}

/// <summary>
/// A private report about one community comment. Reports never mutate
/// comment visibility; any moderation is a separate explicit action.
/// </summary>
public sealed class CommentReport
{
    public const int ExplanationMaxLength = 2000;
    public const int ResolutionSummaryMaxLength = 2000;
    public const int ReconsiderationEvidenceMaxLength = 2000;

    private CommentReport() { }

    private CommentReport(
        Guid reporterUserId,
        Guid commentId,
        CommentReportReason reason,
        string? explanation,
        DateTimeOffset now)
    {
        Id = Guid.CreateVersion7();
        ReporterUserId = reporterUserId;
        CommentId = commentId;
        Reason = reason;
        Explanation = NormalizeOptional(explanation, ExplanationMaxLength, "Report explanation");
        Status = CommentReportStatus.Submitted;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid Id { get; private set; }
    public Guid ReporterUserId { get; private set; }
    public Guid CommentId { get; private set; }
    public CommentReportReason Reason { get; private set; }
    public string? Explanation { get; private set; }
    public CommentReportStatus Status { get; private set; }
    public Guid? ModerationActionId { get; private set; }
    public Guid? DuplicateOfReportId { get; private set; }
    public string? ResolutionSummary { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    public DateTimeOffset? ReconsiderationRequestedAt { get; private set; }
    public string? ReconsiderationEvidence { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static CommentReport Create(
        Guid reporterUserId,
        Guid commentId,
        CommentReportReason reason,
        string? explanation,
        DateTimeOffset now) =>
        new(
            Guard.RequiredId(reporterUserId, "Reporter user id"),
            Guard.RequiredId(commentId, "Comment id"),
            reason,
            explanation,
            now);

    public void StartReview(DateTimeOffset now)
    {
        EnsureReviewable();
        Status = CommentReportStatus.UnderReview;
        ReviewedAt = now;
        UpdatedAt = now;
    }

    public void ResolveActionTaken(
        Guid moderationActionId, string resolutionSummary, DateTimeOffset now)
    {
        EnsureReviewable();
        ModerationActionId = Guard.RequiredId(moderationActionId, "Moderation action id");
        ResolutionSummary = NormalizeRequired(
            resolutionSummary, ResolutionSummaryMaxLength, "Resolution summary");
        Status = CommentReportStatus.ActionTaken;
        ReviewedAt = now;
        UpdatedAt = now;
    }

    public void ResolveNoAction(string resolutionSummary, DateTimeOffset now)
    {
        EnsureReviewable();
        ResolutionSummary = NormalizeRequired(
            resolutionSummary, ResolutionSummaryMaxLength, "Resolution summary");
        Status = CommentReportStatus.NoAction;
        ReviewedAt = now;
        UpdatedAt = now;
    }

    public void MarkDuplicate(Guid primaryReportId, DateTimeOffset now)
    {
        EnsureReviewable();
        DuplicateOfReportId = Guard.RequiredId(primaryReportId, "Primary report id");
        if (DuplicateOfReportId == Id)
            throw new DomainException("A report cannot be a duplicate of itself.");
        Status = CommentReportStatus.Duplicate;
        ReviewedAt = now;
        UpdatedAt = now;
    }

    public void Close(string? resolutionSummary, DateTimeOffset now)
    {
        EnsureReviewable();
        ResolutionSummary = NormalizeOptional(
            resolutionSummary, ResolutionSummaryMaxLength, "Resolution summary");
        Status = CommentReportStatus.Closed;
        ReviewedAt = now;
        UpdatedAt = now;
    }

    public void RequestReconsideration(string newEvidence, DateTimeOffset now)
    {
        if (Status is not (CommentReportStatus.ActionTaken or CommentReportStatus.NoAction
            or CommentReportStatus.Duplicate or CommentReportStatus.Closed))
            throw new DomainException("Reconsideration is available only after a report is resolved.");
        if (ReconsiderationRequestedAt is not null)
            throw new DomainException("Only one reconsideration request is allowed.");
        ReconsiderationEvidence = NormalizeRequired(
            newEvidence, ReconsiderationEvidenceMaxLength, "Reconsideration evidence");
        ReconsiderationRequestedAt = now;
        UpdatedAt = now;
    }

    private void EnsureReviewable()
    {
        if (Status is not (CommentReportStatus.Submitted or CommentReportStatus.UnderReview))
            throw new DomainException("The comment report is already resolved.");
    }

    private static string NormalizeRequired(string value, int maxLength, string field)
    {
        var normalized = Guard.RequiredText(value, field);
        if (normalized.Length > maxLength)
            throw new DomainException($"{field} must be at most {maxLength} characters.");
        return normalized;
    }

    private static string? NormalizeOptional(string? value, int maxLength, string field)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var normalized = value.Trim();
        if (normalized.Length > maxLength)
            throw new DomainException($"{field} must be at most {maxLength} characters.");
        return normalized;
    }
}
