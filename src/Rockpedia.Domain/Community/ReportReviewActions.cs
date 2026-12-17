using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Community;

/// <summary>
/// Immutable, typed history of one CommentReport review transition.
/// The separate entity/table guarantees a real FK to CommentReport.
/// </summary>
public sealed class CommentReportReviewAction
{
    public const int ActorIdMaxLength = 200;

    private CommentReportReviewAction() { }

    private CommentReportReviewAction(
        Guid reportId,
        CommentReportStatus fromStatus,
        CommentReportStatus toStatus,
        string actorId,
        string? resolutionSummary,
        string? internalNote,
        DateTimeOffset now)
    {
        Id = Guid.CreateVersion7();
        ReportId = reportId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ActorId = NormalizeActor(actorId);
        ResolutionSummary = NormalizeSummary(resolutionSummary);
        InternalNote = NormalizeOptional(internalNote);
        CreatedAt = now;
    }

    public Guid Id { get; private set; }
    public Guid ReportId { get; private set; }
    public CommentReportStatus FromStatus { get; private set; }
    public CommentReportStatus ToStatus { get; private set; }
    public string ActorId { get; private set; } = string.Empty;
    public string? ResolutionSummary { get; private set; }
    public string? InternalNote { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static CommentReportReviewAction Create(
        Guid reportId,
        CommentReportStatus fromStatus,
        CommentReportStatus toStatus,
        string actorId,
        string? resolutionSummary,
        string? internalNote,
        DateTimeOffset now)
    {
        Guard.RequiredId(reportId, "Comment report id");
        if (!Enum.IsDefined(fromStatus) || !Enum.IsDefined(toStatus))
            throw new DomainException("Unknown comment report status.");
        if (fromStatus is not (CommentReportStatus.Submitted or CommentReportStatus.UnderReview))
            throw new DomainException("A resolved comment report cannot have another review transition.");
        if (toStatus is CommentReportStatus.Submitted)
            throw new DomainException("A comment report cannot transition back to Submitted.");
        if (fromStatus == toStatus)
            throw new DomainException("A review transition must change the report status.");
        var summary = NormalizeSummary(resolutionSummary);
        if (toStatus is CommentReportStatus.ActionTaken or CommentReportStatus.NoAction
            && summary is null)
            throw new DomainException("A resolution summary is required for this outcome.");

        return new CommentReportReviewAction(
            reportId, fromStatus, toStatus, actorId, summary, internalNote, now);
    }

    private static string NormalizeActor(string value)
    {
        var actor = Guard.RequiredText(value, "Review actor id");
        if (actor.Length > ActorIdMaxLength)
            throw new DomainException($"Review actor id must be at most {ActorIdMaxLength} characters.");
        return actor;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string NormalizeActor(string value)
    {
        var actor = Guard.RequiredText(value, "Review actor id");
        if (actor.Length > ActorIdMaxLength)
            throw new DomainException($"Review actor id must be at most {ActorIdMaxLength} characters.");
        return actor;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? NormalizeSummary(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var summary = value.Trim();
        if (summary.Length > CommentReport.ResolutionSummaryMaxLength)
            throw new DomainException(
                $"Resolution summary must be at most {CommentReport.ResolutionSummaryMaxLength} characters.");
        return summary;
    }
}

/// <summary>
/// Immutable, typed history of one CatalogInformationReport review
/// transition. The separate entity/table guarantees a real FK to the
/// catalog report and never uses a polymorphic target identifier.
/// </summary>
public sealed class CatalogInformationReportReviewAction
{
    public const int ActorIdMaxLength = 200;

    private CatalogInformationReportReviewAction() { }

    private CatalogInformationReportReviewAction(
        Guid reportId,
        CatalogInformationReportStatus fromStatus,
        CatalogInformationReportStatus toStatus,
        string actorId,
        string? resolutionSummary,
        string? internalNote,
        DateTimeOffset now)
    {
        Id = Guid.CreateVersion7();
        ReportId = reportId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ActorId = NormalizeActor(actorId);
        ResolutionSummary = NormalizeSummary(resolutionSummary);
        InternalNote = NormalizeOptional(internalNote);
        CreatedAt = now;
    }

    public Guid Id { get; private set; }
    public Guid ReportId { get; private set; }
    public CatalogInformationReportStatus FromStatus { get; private set; }
    public CatalogInformationReportStatus ToStatus { get; private set; }
    public string ActorId { get; private set; } = string.Empty;
    public string? ResolutionSummary { get; private set; }
    public string? InternalNote { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static CatalogInformationReportReviewAction Create(
        Guid reportId,
        CatalogInformationReportStatus fromStatus,
        CatalogInformationReportStatus toStatus,
        string actorId,
        string? resolutionSummary,
        string? internalNote,
        DateTimeOffset now)
    {
        Guard.RequiredId(reportId, "Catalog information report id");
        if (!Enum.IsDefined(fromStatus) || !Enum.IsDefined(toStatus))
            throw new DomainException("Unknown catalog information report status.");
        if (fromStatus is not (CatalogInformationReportStatus.Submitted
            or CatalogInformationReportStatus.UnderReview
            or CatalogInformationReportStatus.AcceptedForCorrection))
            throw new DomainException("A resolved catalog report cannot have another review transition.");
        if (toStatus is CatalogInformationReportStatus.Submitted)
            throw new DomainException("A catalog report cannot transition back to Submitted.");
        if (fromStatus == toStatus)
            throw new DomainException("A review transition must change the report status.");
        if (fromStatus == CatalogInformationReportStatus.AcceptedForCorrection
            && toStatus != CatalogInformationReportStatus.Corrected)
            throw new DomainException(
                "An accepted catalog report can only transition to Corrected.");
        if (toStatus == CatalogInformationReportStatus.Corrected
            && fromStatus != CatalogInformationReportStatus.AcceptedForCorrection)
            throw new DomainException(
                "A catalog report must be accepted before it can be corrected.");

        var summary = NormalizeSummary(resolutionSummary);
        if (toStatus is CatalogInformationReportStatus.AcceptedForCorrection
            or CatalogInformationReportStatus.Corrected
            or CatalogInformationReportStatus.NotSubstantiated
            or CatalogInformationReportStatus.UnableToVerify
            or CatalogInformationReportStatus.OutOfScope
            && summary is null)
            throw new DomainException("A resolution summary is required for this outcome.");

        return new CatalogInformationReportReviewAction(
            reportId, fromStatus, toStatus, actorId, summary, internalNote, now);
    }

    private static string? NormalizeSummary(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var summary = value.Trim();
        if (summary.Length > CatalogInformationReport.ResolutionSummaryMaxLength)
            throw new DomainException(
                $"Resolution summary must be at most {CatalogInformationReport.ResolutionSummaryMaxLength} characters.");
        return summary;
    }
}
