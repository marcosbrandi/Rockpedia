using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Common;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

/// <summary>Stores catalog status as its lowercase physical value (P2-13).</summary>
internal sealed class CatalogStatusConverter()
    : ValueConverter<CatalogStatus, string>(
        status => status.ToStorageValue(),
        value => value switch
        {
            "draft" => CatalogStatus.Draft,
            "published" => CatalogStatus.Published,
            "archived" => CatalogStatus.Archived,
            _ => throw new DomainException($"Unknown catalog status '{value}'."),
        });

/// <summary>Stores partial-date precision as its Q6 physical value.</summary>
internal sealed class PartialDatePrecisionConverter()
    : ValueConverter<PartialDatePrecision, string>(
        precision => precision switch
        {
            PartialDatePrecision.Exact => "exact",
            PartialDatePrecision.Circa => "circa",
            PartialDatePrecision.Before => "before",
            PartialDatePrecision.After => "after",
            PartialDatePrecision.OnOrBefore => "on_or_before",
            PartialDatePrecision.OnOrAfter => "on_or_after",
            _ => throw new DomainException($"Unknown partial date precision '{precision}'."),
        },
        value => PartialDate.ParsePrecision(value));

internal sealed class AuditActorTypeConverter()
    : ValueConverter<AuditActorType, string>(
        actorType => actorType switch
        {
            AuditActorType.HumanUser => "human_user",
            AuditActorType.Admin => "admin",
            AuditActorType.Agent => "agent",
            AuditActorType.Integration => "integration",
            AuditActorType.AutomatedProcess => "automated_process",
            _ => throw new DomainException($"Unknown audit actor type '{actorType}'."),
        },
        value => value switch
        {
            "human_user" => AuditActorType.HumanUser,
            "admin" => AuditActorType.Admin,
            "agent" => AuditActorType.Agent,
            "integration" => AuditActorType.Integration,
            "automated_process" => AuditActorType.AutomatedProcess,
            _ => throw new DomainException($"Unknown audit actor type '{value}'."),
        });

internal sealed class AuditOutcomeConverter()
    : ValueConverter<AuditOutcome, string>(
        outcome => outcome switch
        {
            AuditOutcome.Succeeded => "succeeded",
            AuditOutcome.Failed => "failed",
            AuditOutcome.RolledBack => "rolled_back",
            _ => throw new DomainException($"Unknown audit outcome '{outcome}'."),
        },
        value => value switch
        {
            "succeeded" => AuditOutcome.Succeeded,
            "failed" => AuditOutcome.Failed,
            "rolled_back" => AuditOutcome.RolledBack,
            _ => throw new DomainException($"Unknown audit outcome '{value}'."),
        });
