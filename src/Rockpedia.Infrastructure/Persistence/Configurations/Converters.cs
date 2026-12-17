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
