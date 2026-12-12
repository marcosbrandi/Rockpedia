using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Auditing;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

/// <summary>
/// Q9 audit table. Append-only behavior, hash chaining and redaction are
/// enforced by the audit writer in the use-case step; this mapping fixes
/// the physical shape, checks and history indexes. Partitioning and
/// restricted database privileges remain a later hardening step.
/// </summary>
internal sealed class AuditEventConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    public void Configure(EntityTypeBuilder<AuditEvent> builder)
    {
        builder.ToTable("audit_events", "audit", table =>
        {
            table.HasCheckConstraint("ck_audit_events_sequence", "sequence > 0");
            table.HasCheckConstraint(
                "ck_audit_events_actor_type",
                "actor_type IN ('human_user', 'admin', 'agent', 'integration', 'automated_process')");
            table.HasCheckConstraint(
                "ck_audit_events_outcome",
                "outcome IN ('succeeded', 'failed', 'rolled_back')");
            table.HasCheckConstraint(
                "ck_audit_events_hashes",
                "char_length(previous_hash) = 64 AND char_length(row_hash) = 64");
            table.HasCheckConstraint(
                "ck_audit_events_failure_reason",
                "outcome = 'succeeded' OR failure_reason IS NOT NULL");
        });

        builder.HasKey(auditEvent => auditEvent.Id);
        builder.Property(auditEvent => auditEvent.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(auditEvent => auditEvent.Sequence).HasColumnName("sequence").IsRequired();
        builder.Property(auditEvent => auditEvent.OccurredAtUtc)
            .HasColumnName("occurred_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.Property(auditEvent => auditEvent.ActorType)
            .HasColumnName("actor_type")
            .HasConversion(new AuditActorTypeConverter())
            .IsRequired();
        builder.Property(auditEvent => auditEvent.ActorId).HasColumnName("actor_id").IsRequired();
        builder.Property(auditEvent => auditEvent.CorrelationId)
            .HasColumnName("correlation_id")
            .IsRequired();
        builder.Property(auditEvent => auditEvent.EntityType)
            .HasColumnName("entity_type")
            .IsRequired();
        builder.Property(auditEvent => auditEvent.EntityId).HasColumnName("entity_id").IsRequired();
        builder.Property(auditEvent => auditEvent.Operation).HasColumnName("operation").IsRequired();
        builder.Property(auditEvent => auditEvent.BeforeJson)
            .HasColumnName("before_json")
            .HasColumnType("jsonb");
        builder.Property(auditEvent => auditEvent.AfterJson)
            .HasColumnName("after_json")
            .HasColumnType("jsonb");
        builder.Property(auditEvent => auditEvent.Outcome)
            .HasColumnName("outcome")
            .HasConversion(new AuditOutcomeConverter())
            .IsRequired();
        builder.Property(auditEvent => auditEvent.FailureReason).HasColumnName("failure_reason");
        builder.Property(auditEvent => auditEvent.HashAlgorithmVersion)
            .HasColumnName("hash_algorithm_version")
            .IsRequired();
        builder.Property(auditEvent => auditEvent.PreviousHash)
            .HasColumnName("previous_hash")
            .HasMaxLength(64)
            .IsRequired();
        builder.Property(auditEvent => auditEvent.RowHash)
            .HasColumnName("row_hash")
            .HasMaxLength(64)
            .IsRequired();

        builder.HasIndex(auditEvent => auditEvent.Sequence)
            .IsUnique()
            .HasDatabaseName("ux_audit_events_sequence");
        builder.HasIndex(auditEvent => new
            {
                auditEvent.EntityType,
                auditEvent.EntityId,
                auditEvent.OccurredAtUtc,
            })
            .IsDescending(false, false, true)
            .HasDatabaseName("ix_audit_events_entity_history");
        builder.HasIndex(auditEvent => new { auditEvent.ActorId, auditEvent.OccurredAtUtc })
            .HasDatabaseName("ix_audit_events_actor");
        builder.HasIndex(auditEvent => auditEvent.CorrelationId)
            .HasDatabaseName("ix_audit_events_correlation");
        builder.HasIndex(auditEvent => new { auditEvent.OccurredAtUtc, auditEvent.Sequence })
            .HasMethod("brin")
            .HasDatabaseName("ix_audit_events_time_sequence_brin");
    }
}
