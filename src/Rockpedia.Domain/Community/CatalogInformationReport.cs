using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Community;

public enum CatalogReportTargetType
{
    Artist,
    Person,
    Title,
    Song,
    LineUp,
    LineUpMember,
    TitleCredit,
    SongCredit,
    Release,
    ReleaseMedium,
    Track,
    Recording,
    RecordingVersion,
}

public enum CatalogInformationReportReason
{
    IncorrectInformation,
    MissingInformation,
    DuplicateRecord,
    IncorrectRelationship,
    OutdatedInformation,
    Other,
}

public enum CatalogInformationReportStatus
{
    Submitted,
    UnderReview,
    AcceptedForCorrection,
    Corrected,
    NotSubstantiated,
    Duplicate,
    UnableToVerify,
    OutOfScope,
    Closed,
}

public static class CatalogInformationReportStatusExtensions
{
    public static string ToStorageValue(this CatalogInformationReportStatus status) => status switch
    {
        CatalogInformationReportStatus.Submitted => "submitted",
        CatalogInformationReportStatus.UnderReview => "under_review",
        CatalogInformationReportStatus.AcceptedForCorrection => "accepted_for_correction",
        CatalogInformationReportStatus.Corrected => "corrected",
        CatalogInformationReportStatus.NotSubstantiated => "not_substantiated",
        CatalogInformationReportStatus.Duplicate => "duplicate",
        CatalogInformationReportStatus.UnableToVerify => "unable_to_verify",
        CatalogInformationReportStatus.OutOfScope => "out_of_scope",
        CatalogInformationReportStatus.Closed => "closed",
        _ => throw new DomainException($"Unknown catalog report status '{status}'."),
    };
}

/// <summary>
/// A private alert that a shared catalog fact may be incorrect. It is
/// never an edit command. Exactly one typed target FK is populated.
/// </summary>
public sealed class CatalogInformationReport
{
    public const int FieldKeyMaxLength = 200;
    public const int ExplanationMaxLength = 2000;
    public const int SuggestedCorrectionMaxLength = 2000;
    public const int DetailsMaxLength = 1000;
    public const int ResolutionSummaryMaxLength = 2000;
    public const int ReconsiderationEvidenceMaxLength = 2000;

    private CatalogInformationReport() { }

    private CatalogInformationReport(
        Guid reporterUserId,
        CatalogReportTargetType targetType,
        Guid targetId,
        CatalogInformationReportReason reason,
        string? fieldKey,
        string explanation,
        string? suggestedCorrection,
        string? details,
        DateTimeOffset now)
    {
        Id = Guid.CreateVersion7();
        ReporterUserId = reporterUserId;
        (ArtistId, PersonId, TitleId, SongId, LineUpId, LineUpMemberId,
            TitleCreditId, SongCreditId, ReleaseId, ReleaseMediumId, TrackId,
            RecordingId, RecordingVersionId) = SetTarget(targetType, targetId);
        Reason = reason;
        FieldKey = NormalizeOptional(fieldKey, FieldKeyMaxLength, "Field key");
        Explanation = NormalizeRequired(explanation, ExplanationMaxLength, "Report explanation");
        SuggestedCorrection = NormalizeOptional(
            suggestedCorrection, SuggestedCorrectionMaxLength, "Suggested correction");
        Details = NormalizeOptional(details, DetailsMaxLength, "Report details");
        Status = CatalogInformationReportStatus.Submitted;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid Id { get; private set; }
    public Guid ReporterUserId { get; private set; }
    public Guid? ArtistId { get; private set; }
    public Guid? PersonId { get; private set; }
    public Guid? TitleId { get; private set; }
    public Guid? SongId { get; private set; }
    public Guid? LineUpId { get; private set; }
    public Guid? LineUpMemberId { get; private set; }
    public Guid? TitleCreditId { get; private set; }
    public Guid? SongCreditId { get; private set; }
    public Guid? ReleaseId { get; private set; }
    public Guid? ReleaseMediumId { get; private set; }
    public Guid? TrackId { get; private set; }
    public Guid? RecordingId { get; private set; }
    public Guid? RecordingVersionId { get; private set; }
    public CatalogInformationReportReason Reason { get; private set; }
    public string? FieldKey { get; private set; }
    public string Explanation { get; private set; } = string.Empty;
    public string? SuggestedCorrection { get; private set; }
    public string? Details { get; private set; }
    public CatalogInformationReportStatus Status { get; private set; }
    public Guid? DuplicateOfReportId { get; private set; }
    public Guid? CatalogEditAuditEventId { get; private set; }
    public string? ResolutionSummary { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    public DateTimeOffset? ReconsiderationRequestedAt { get; private set; }
    public string? ReconsiderationEvidence { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public CatalogReportTargetType TargetType =>
        ArtistId is not null ? CatalogReportTargetType.Artist :
        PersonId is not null ? CatalogReportTargetType.Person :
        TitleId is not null ? CatalogReportTargetType.Title :
        SongId is not null ? CatalogReportTargetType.Song :
        LineUpId is not null ? CatalogReportTargetType.LineUp :
        LineUpMemberId is not null ? CatalogReportTargetType.LineUpMember :
        TitleCreditId is not null ? CatalogReportTargetType.TitleCredit :
        SongCreditId is not null ? CatalogReportTargetType.SongCredit :
        ReleaseId is not null ? CatalogReportTargetType.Release :
        ReleaseMediumId is not null ? CatalogReportTargetType.ReleaseMedium :
        TrackId is not null ? CatalogReportTargetType.Track :
        RecordingId is not null ? CatalogReportTargetType.Recording :
        CatalogReportTargetType.RecordingVersion;

    public Guid TargetId =>
        ArtistId ?? PersonId ?? TitleId ?? SongId ?? LineUpId ?? LineUpMemberId ??
        TitleCreditId ?? SongCreditId ?? ReleaseId ?? ReleaseMediumId ?? TrackId ??
        RecordingId ?? RecordingVersionId ?? Guid.Empty;

    public static CatalogInformationReport Create(
        Guid reporterUserId,
        CatalogReportTargetType targetType,
        Guid targetId,
        CatalogInformationReportReason reason,
        string? fieldKey,
        string explanation,
        string? suggestedCorrection,
        string? details,
        DateTimeOffset now)
    {
        Guard.RequiredId(reporterUserId, "Reporter user id");
        Guard.RequiredId(targetId, "Catalog report target id");
        if (!Enum.IsDefined(targetType))
            throw new DomainException("Unknown catalog report target type.");
        if (!Enum.IsDefined(reason))
            throw new DomainException("Unknown catalog report reason.");
        return new CatalogInformationReport(
            reporterUserId, targetType, targetId, reason, fieldKey,
            explanation, suggestedCorrection, details, now);
    }

    public void StartReview(DateTimeOffset now)
    {
        EnsureReviewable();
        Status = CatalogInformationReportStatus.UnderReview;
        ReviewedAt = now;
        UpdatedAt = now;
    }

    public void AcceptForCorrection(string resolutionSummary, DateTimeOffset now)
    {
        EnsureReviewable();
        ResolutionSummary = NormalizeRequired(
            resolutionSummary, ResolutionSummaryMaxLength, "Resolution summary");
        Status = CatalogInformationReportStatus.AcceptedForCorrection;
        ReviewedAt = now;
        UpdatedAt = now;
    }

    /// <summary>Call only after the separate catalog edit has succeeded;
    /// the audit event ID provides a durable link to that completed write.</summary>
    public void MarkCorrected(
        Guid catalogEditAuditEventId, string resolutionSummary, DateTimeOffset now)
    {
        if (Status != CatalogInformationReportStatus.AcceptedForCorrection)
            throw new DomainException("Only an accepted report can be marked corrected.");
        var auditEventId = Guard.RequiredId(
            catalogEditAuditEventId, "Catalog edit audit event id");
        var summary = NormalizeRequired(
            resolutionSummary, ResolutionSummaryMaxLength, "Resolution summary");
        CatalogEditAuditEventId = auditEventId;
        ResolutionSummary = summary;
        Status = CatalogInformationReportStatus.Corrected;
        ReviewedAt = now;
        UpdatedAt = now;
    }

    public void Resolve(
        CatalogInformationReportStatus outcome, string? resolutionSummary, DateTimeOffset now)
    {
        EnsureReviewable();
        if (outcome is not (CatalogInformationReportStatus.NotSubstantiated
            or CatalogInformationReportStatus.UnableToVerify
            or CatalogInformationReportStatus.OutOfScope
            or CatalogInformationReportStatus.Closed))
            throw new DomainException("The selected catalog report outcome is not a direct resolution.");
        ResolutionSummary = NormalizeOptional(
            resolutionSummary, ResolutionSummaryMaxLength, "Resolution summary");
        if (outcome != CatalogInformationReportStatus.Closed && ResolutionSummary is null)
            throw new DomainException("A resolution summary is required for this outcome.");
        Status = outcome;
        ReviewedAt = now;
        UpdatedAt = now;
    }

    public void MarkDuplicate(Guid primaryReportId, DateTimeOffset now)
    {
        EnsureReviewable();
        var duplicateId = Guard.RequiredId(primaryReportId, "Primary report id");
        if (duplicateId == Id)
            throw new DomainException("A report cannot be a duplicate of itself.");
        DuplicateOfReportId = duplicateId;
        Status = CatalogInformationReportStatus.Duplicate;
        ReviewedAt = now;
        UpdatedAt = now;
    }

    public void RequestReconsideration(string newEvidence, DateTimeOffset now)
    {
        if (Status is CatalogInformationReportStatus.Submitted
            or CatalogInformationReportStatus.UnderReview
            or CatalogInformationReportStatus.AcceptedForCorrection)
            throw new DomainException("Reconsideration is available only after a report is resolved.");
        if (ReconsiderationRequestedAt is not null)
            throw new DomainException("Only one reconsideration request is allowed.");
        ReconsiderationEvidence = NormalizeRequired(
            newEvidence, ReconsiderationEvidenceMaxLength, "Reconsideration evidence");
        ReconsiderationRequestedAt = now;
        Status = CatalogInformationReportStatus.Submitted;
        ReviewedAt = null;
        UpdatedAt = now;
    }

    private void EnsureReviewable()
    {
        if (Status is not (CatalogInformationReportStatus.Submitted
            or CatalogInformationReportStatus.UnderReview))
            throw new DomainException("The catalog information report is already resolved.");
    }

    private static (Guid?, Guid?, Guid?, Guid?, Guid?, Guid?, Guid?, Guid?, Guid?, Guid?, Guid?, Guid?, Guid?)
        SetTarget(CatalogReportTargetType targetType, Guid targetId) => targetType switch
    {
        CatalogReportTargetType.Artist => (targetId, null, null, null, null, null, null, null, null, null, null, null, null),
        CatalogReportTargetType.Person => (null, targetId, null, null, null, null, null, null, null, null, null, null, null),
        CatalogReportTargetType.Title => (null, null, targetId, null, null, null, null, null, null, null, null, null, null),
        CatalogReportTargetType.Song => (null, null, null, targetId, null, null, null, null, null, null, null, null, null),
        CatalogReportTargetType.LineUp => (null, null, null, null, targetId, null, null, null, null, null, null, null, null),
        CatalogReportTargetType.LineUpMember => (null, null, null, null, null, targetId, null, null, null, null, null, null, null),
        CatalogReportTargetType.TitleCredit => (null, null, null, null, null, null, targetId, null, null, null, null, null, null),
        CatalogReportTargetType.SongCredit => (null, null, null, null, null, null, null, targetId, null, null, null, null, null),
        CatalogReportTargetType.Release => (null, null, null, null, null, null, null, null, targetId, null, null, null, null),
        CatalogReportTargetType.ReleaseMedium => (null, null, null, null, null, null, null, null, null, targetId, null, null, null),
        CatalogReportTargetType.Track => (null, null, null, null, null, null, null, null, null, null, targetId, null, null),
        CatalogReportTargetType.Recording => (null, null, null, null, null, null, null, null, null, null, null, targetId, null),
        CatalogReportTargetType.RecordingVersion => (null, null, null, null, null, null, null, null, null, null, null, null, targetId),
        _ => throw new DomainException("Unknown catalog report target type."),
    };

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
