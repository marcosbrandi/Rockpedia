using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Community;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

/// <summary>Stores catalog status as its lowercase physical value (P2-13).</summary>
internal sealed class CatalogStatusConverter()
    : ValueConverter<CatalogStatus, string>(
        status => status.ToStorageValue(),
        value => FromStorage(value))
{
    private static CatalogStatus FromStorage(string value) => value switch
    {
        "draft" => CatalogStatus.Draft,
        "published" => CatalogStatus.Published,
        "archived" => CatalogStatus.Archived,
        _ => throw new DomainException($"Unknown catalog status '{value}'."),
    };
}

/// <summary>Stores partial-date precision as its Q6 physical value.</summary>
internal sealed class PartialDatePrecisionConverter()
    : ValueConverter<PartialDatePrecision, string>(
        precision => ToStorage(precision),
        value => PartialDate.ParsePrecision(value))
{
    private static string ToStorage(PartialDatePrecision precision) => precision switch
    {
        PartialDatePrecision.Exact => "exact",
        PartialDatePrecision.Circa => "circa",
        PartialDatePrecision.Before => "before",
        PartialDatePrecision.After => "after",
        PartialDatePrecision.OnOrBefore => "on_or_before",
        PartialDatePrecision.OnOrAfter => "on_or_after",
        _ => throw new DomainException($"Unknown partial date precision '{precision}'."),
    };
}

internal sealed class AuditActorTypeConverter()
    : ValueConverter<AuditActorType, string>(
        actorType => ToStorage(actorType),
        value => FromStorage(value))
{
    private static string ToStorage(AuditActorType actorType) => actorType switch
    {
        AuditActorType.HumanUser => "human_user",
        AuditActorType.Admin => "admin",
        AuditActorType.Agent => "agent",
        AuditActorType.Integration => "integration",
        AuditActorType.AutomatedProcess => "automated_process",
        _ => throw new DomainException($"Unknown audit actor type '{actorType}'."),
    };

    private static AuditActorType FromStorage(string value) => value switch
    {
        "human_user" => AuditActorType.HumanUser,
        "admin" => AuditActorType.Admin,
        "agent" => AuditActorType.Agent,
        "integration" => AuditActorType.Integration,
        "automated_process" => AuditActorType.AutomatedProcess,
        _ => throw new DomainException($"Unknown audit actor type '{value}'."),
    };
}

internal sealed class AuditOutcomeConverter()
    : ValueConverter<AuditOutcome, string>(
        outcome => ToStorage(outcome),
        value => FromStorage(value))
{
    private static string ToStorage(AuditOutcome outcome) => outcome switch
    {
        AuditOutcome.Succeeded => "succeeded",
        AuditOutcome.Failed => "failed",
        AuditOutcome.RolledBack => "rolled_back",
        _ => throw new DomainException($"Unknown audit outcome '{outcome}'."),
    };

    private static AuditOutcome FromStorage(string value) => value switch
    {
        "succeeded" => AuditOutcome.Succeeded,
        "failed" => AuditOutcome.Failed,
        "rolled_back" => AuditOutcome.RolledBack,
        _ => throw new DomainException($"Unknown audit outcome '{value}'."),
    };
}

/// <summary>Stores collection item status as its physical value.</summary>
internal sealed class CollectionItemStatusConverter()
    : ValueConverter<CollectionItemStatus, string>(
        status => status.ToStorageValue(),
        value => FromStorage(value))
{
    private static CollectionItemStatus FromStorage(string value) => value switch
    {
        "owned" => CollectionItemStatus.Owned,
        "wishlist" => CollectionItemStatus.Wishlist,
        _ => throw new DomainException($"Unknown collection item status '{value}'."),
    };
}

/// <summary>Stores comment moderation state as its physical value.</summary>
internal sealed class CommentModerationStateConverter()
    : ValueConverter<CommentModerationState, string>(
        state => state.ToStorageValue(),
        value => FromStorage(value))
{
    private static CommentModerationState FromStorage(string value) => value switch
    {
        "visible" => CommentModerationState.Visible,
        "hidden" => CommentModerationState.Hidden,
        "removed" => CommentModerationState.Removed,
        _ => throw new DomainException($"Unknown comment moderation state '{value}'."),
    };
}

/// <summary>Stores source type as its physical value.</summary>
internal sealed class SourceTypeConverter()
    : ValueConverter<SourceType, string>(
        type => type.ToStorageValue(),
        value => SourceTypeExtensions.ParseSourceType(value));


internal sealed class CommentModerationActionTypeConverter()
    : ValueConverter<CommentModerationActionType, string>(
        value => ToStorage(value),
        value => FromStorage(value))
{
    private static string ToStorage(CommentModerationActionType value) => value switch
    {
        CommentModerationActionType.Hide => "hide",
        CommentModerationActionType.Remove => "remove",
        CommentModerationActionType.Restore => "restore",
        _ => throw new DomainException($"Unknown moderation action '{value}'."),
    };

    private static CommentModerationActionType FromStorage(string value) => value switch
    {
        "hide" => CommentModerationActionType.Hide,
        "remove" => CommentModerationActionType.Remove,
        "restore" => CommentModerationActionType.Restore,
        _ => throw new DomainException($"Unknown moderation action '{value}'."),
    };
}

internal sealed class CommentModerationReasonConverter()
    : ValueConverter<CommentModerationReason, string>(
        value => ToStorage(value),
        value => FromStorage(value))
{
    private static string ToStorage(CommentModerationReason value) => value switch
    {
        CommentModerationReason.SpamOrAdvertising => "spam_or_advertising",
        CommentModerationReason.HarassmentOrAbuse => "harassment_or_abuse",
        CommentModerationReason.HateOrDiscrimination => "hate_or_discrimination",
        CommentModerationReason.PersonalOrSensitiveInformation => "personal_or_sensitive_information",
        CommentModerationReason.OffTopicOrDisruptive => "off_topic_or_disruptive",
        CommentModerationReason.CopyrightOrAttribution => "copyright_or_attribution",
        CommentModerationReason.Other => "other",
        _ => throw new DomainException($"Unknown moderation reason '{value}'."),
    };

    private static CommentModerationReason FromStorage(string value) => value switch
    {
        "spam_or_advertising" => CommentModerationReason.SpamOrAdvertising,
        "harassment_or_abuse" => CommentModerationReason.HarassmentOrAbuse,
        "hate_or_discrimination" => CommentModerationReason.HateOrDiscrimination,
        "personal_or_sensitive_information" => CommentModerationReason.PersonalOrSensitiveInformation,
        "off_topic_or_disruptive" => CommentModerationReason.OffTopicOrDisruptive,
        "copyright_or_attribution" => CommentModerationReason.CopyrightOrAttribution,
        "other" => CommentModerationReason.Other,
        _ => throw new DomainException($"Unknown moderation reason '{value}'."),
    };
}

internal sealed class CommentReportReasonConverter()
    : ValueConverter<CommentReportReason, string>(
        value => ToStorage(value),
        value => FromStorage(value))
{
    private static string ToStorage(CommentReportReason value) => value switch
    {
        CommentReportReason.SpamOrAdvertising => "spam_or_advertising",
        CommentReportReason.HarassmentOrAbuse => "harassment_or_abuse",
        CommentReportReason.HateOrDiscrimination => "hate_or_discrimination",
        CommentReportReason.PersonalOrSensitiveInformation => "personal_or_sensitive_information",
        CommentReportReason.OffTopicOrDisruptive => "off_topic_or_disruptive",
        CommentReportReason.CopyrightOrAttribution => "copyright_or_attribution",
        CommentReportReason.Other => "other",
        _ => throw new DomainException($"Unknown comment report reason '{value}'."),
    };

    private static CommentReportReason FromStorage(string value) => value switch
    {
        "spam_or_advertising" => CommentReportReason.SpamOrAdvertising,
        "harassment_or_abuse" => CommentReportReason.HarassmentOrAbuse,
        "hate_or_discrimination" => CommentReportReason.HateOrDiscrimination,
        "personal_or_sensitive_information" => CommentReportReason.PersonalOrSensitiveInformation,
        "off_topic_or_disruptive" => CommentReportReason.OffTopicOrDisruptive,
        "copyright_or_attribution" => CommentReportReason.CopyrightOrAttribution,
        "other" => CommentReportReason.Other,
        _ => throw new DomainException($"Unknown comment report reason '{value}'."),
    };
}

internal sealed class CommentReportStatusConverter()
    : ValueConverter<CommentReportStatus, string>(
        status => status.ToStorageValue(),
        value => FromStorage(value))
{
    private static CommentReportStatus FromStorage(string value) => value switch
    {
        "submitted" => CommentReportStatus.Submitted,
        "under_review" => CommentReportStatus.UnderReview,
        "action_taken" => CommentReportStatus.ActionTaken,
        "no_action" => CommentReportStatus.NoAction,
        "duplicate" => CommentReportStatus.Duplicate,
        "closed" => CommentReportStatus.Closed,
        _ => throw new DomainException($"Unknown comment report status '{value}'."),
    };
}

internal sealed class CatalogInformationReportReasonConverter()
    : ValueConverter<CatalogInformationReportReason, string>(
        value => ToStorage(value),
        value => FromStorage(value))
{
    private static string ToStorage(CatalogInformationReportReason value) => value switch
    {
        CatalogInformationReportReason.IncorrectInformation => "incorrect_information",
        CatalogInformationReportReason.MissingInformation => "missing_information",
        CatalogInformationReportReason.DuplicateRecord => "duplicate_record",
        CatalogInformationReportReason.IncorrectRelationship => "incorrect_relationship",
        CatalogInformationReportReason.OutdatedInformation => "outdated_information",
        CatalogInformationReportReason.Other => "other",
        _ => throw new DomainException($"Unknown catalog report reason '{value}'."),
    };

    private static CatalogInformationReportReason FromStorage(string value) => value switch
    {
        "incorrect_information" => CatalogInformationReportReason.IncorrectInformation,
        "missing_information" => CatalogInformationReportReason.MissingInformation,
        "duplicate_record" => CatalogInformationReportReason.DuplicateRecord,
        "incorrect_relationship" => CatalogInformationReportReason.IncorrectRelationship,
        "outdated_information" => CatalogInformationReportReason.OutdatedInformation,
        "other" => CatalogInformationReportReason.Other,
        _ => throw new DomainException($"Unknown catalog report reason '{value}'."),
    };
}

internal sealed class CatalogInformationReportStatusConverter()
    : ValueConverter<CatalogInformationReportStatus, string>(
        status => status.ToStorageValue(),
        value => FromStorage(value))
{
    private static CatalogInformationReportStatus FromStorage(string value) => value switch
    {
        "submitted" => CatalogInformationReportStatus.Submitted,
        "under_review" => CatalogInformationReportStatus.UnderReview,
        "accepted_for_correction" => CatalogInformationReportStatus.AcceptedForCorrection,
        "corrected" => CatalogInformationReportStatus.Corrected,
        "not_substantiated" => CatalogInformationReportStatus.NotSubstantiated,
        "duplicate" => CatalogInformationReportStatus.Duplicate,
        "unable_to_verify" => CatalogInformationReportStatus.UnableToVerify,
        "out_of_scope" => CatalogInformationReportStatus.OutOfScope,
        "closed" => CatalogInformationReportStatus.Closed,
        _ => throw new DomainException($"Unknown catalog report status '{value}'."),
    };
}
