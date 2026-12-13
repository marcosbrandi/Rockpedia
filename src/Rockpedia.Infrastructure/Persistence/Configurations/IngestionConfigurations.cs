using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Rockpedia.Domain.Ingestion;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

/// <summary>Ingestion run persistence (owner design 2026-12-13). Same
/// physical conventions as the catalog (P1-A): UUIDv7 keys, snake_case
/// English names, RESTRICT foreign keys, xmin concurrency. Proposal
/// payloads are JSONB, validated server-side before insert.</summary>
internal sealed class IngestionRunConfiguration : IEntityTypeConfiguration<IngestionRun>
{
    public void Configure(EntityTypeBuilder<IngestionRun> builder)
    {
        builder.ToTable("ingestion_runs", table =>
        {
            table.HasCheckConstraint("ck_ingestion_runs_status",
                "status IN ('pending', 'running', 'completed', 'failed', 'promoted', 'cancelled')");
            table.HasCheckConstraint("ck_ingestion_runs_target_type",
                "target_type IN ('artist', 'person', 'title', 'song')");
            table.HasCheckConstraint("ck_ingestion_runs_agent_version", "agent_version >= 1");
        });
        CatalogEntityConfiguration.ConfigureConcurrencyToken(builder);
        builder.HasKey(run => run.Id);
        builder.Property(run => run.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(run => run.AgentKey).HasColumnName("agent_key")
            .HasMaxLength(IngestionRun.AgentKeyMaxLength).IsRequired();
        builder.Property(run => run.AgentVersion).HasColumnName("agent_version").IsRequired();
        builder.Property(run => run.TargetType).HasColumnName("target_type")
            .HasConversion(new AgentTargetConverter()).IsRequired();
        builder.Property(run => run.TargetId).HasColumnName("target_id").IsRequired();
        builder.Property(run => run.TargetName).HasColumnName("target_name")
            .HasMaxLength(IngestionRun.TargetNameMaxLength).IsRequired();
        builder.Property(run => run.Status).HasColumnName("status")
            .HasConversion(new IngestionRunStatusConverter()).IsRequired();
        builder.Property(run => run.Actor).HasColumnName("actor")
            .HasMaxLength(IngestionRun.ActorMaxLength).IsRequired();
        builder.Property(run => run.Error).HasColumnName("error")
            .HasMaxLength(IngestionRun.ErrorMaxLength);
        builder.Property(run => run.CreatedAt).HasColumnName("created_at_utc")
            .HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(run => run.UpdatedAt).HasColumnName("updated_at_utc")
            .HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(run => run.StartedAt).HasColumnName("started_at_utc")
            .HasColumnType("timestamp with time zone");
        builder.Property(run => run.CompletedAt).HasColumnName("completed_at_utc")
            .HasColumnType("timestamp with time zone");
        builder.HasIndex(run => new { run.TargetType, run.TargetId, run.CreatedAt })
            .HasDatabaseName("ix_ingestion_runs_target_created");
    }
}

internal sealed class IngestionRunEventConfiguration : IEntityTypeConfiguration<IngestionRunEvent>
{
    public void Configure(EntityTypeBuilder<IngestionRunEvent> builder)
    {
        builder.ToTable("ingestion_run_events", table =>
            table.HasCheckConstraint("ck_ingestion_run_events_sequence", "sequence >= 1"));
        CatalogEntityConfiguration.ConfigureConcurrencyToken(builder);
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(e => e.IngestionRunId).HasColumnName("ingestion_run_id").IsRequired();
        builder.Property(e => e.Sequence).HasColumnName("sequence").IsRequired();
        builder.Property(e => e.Message).HasColumnName("message")
            .HasMaxLength(IngestionRunEvent.MessageMaxLength).IsRequired();
        builder.Property(e => e.CreatedAt).HasColumnName("created_at_utc")
            .HasColumnType("timestamp with time zone").IsRequired();
        builder.HasOne<IngestionRun>().WithMany()
            .HasForeignKey(e => e.IngestionRunId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(e => new { e.IngestionRunId, e.Sequence }).IsUnique()
            .HasDatabaseName("ux_ingestion_run_events_run_sequence");
    }
}

internal sealed class IngestionProposalItemConfiguration
    : IEntityTypeConfiguration<IngestionProposalItem>
{
    public void Configure(EntityTypeBuilder<IngestionProposalItem> builder)
    {
        builder.ToTable("ingestion_proposal_items", table =>
        {
            table.HasCheckConstraint("ck_ingestion_proposal_items_kind",
                "kind IN ('artist_details', 'person', 'title', 'song', 'line_up', " +
                "'line_up_member', 'credit', 'evidence')");
            table.HasCheckConstraint("ck_ingestion_proposal_items_status",
                "status IN ('pending', 'promoted', 'rejected')");
        });
        CatalogEntityConfiguration.ConfigureConcurrencyToken(builder);
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(item => item.IngestionRunId).HasColumnName("ingestion_run_id").IsRequired();
        builder.Property(item => item.ClientRef).HasColumnName("client_ref")
            .HasMaxLength(IngestionProposalItem.ClientRefMaxLength).IsRequired();
        builder.Property(item => item.Kind).HasColumnName("kind")
            .HasConversion(new IngestionItemKindConverter()).IsRequired();
        builder.Property(item => item.Summary).HasColumnName("summary")
            .HasMaxLength(IngestionProposalItem.SummaryMaxLength).IsRequired();
        builder.Property(item => item.PayloadJson).HasColumnName("payload")
            .HasColumnType("jsonb").IsRequired();
        builder.Property(item => item.SourceTitle).HasColumnName("source_title")
            .HasMaxLength(IngestionProposalItem.SourceTitleMaxLength);
        builder.Property(item => item.SourceUrl).HasColumnName("source_url")
            .HasMaxLength(IngestionProposalItem.SourceUrlMaxLength);
        builder.Property(item => item.SourceAccessedDate).HasColumnName("source_accessed_date")
            .HasColumnType("date");
        builder.Property(item => item.Confidence).HasColumnName("confidence")
            .HasMaxLength(IngestionProposalItem.ConfidenceMaxLength);
        builder.Property(item => item.DuplicateOfId).HasColumnName("duplicate_of_id");
        builder.Property(item => item.Conflict).HasColumnName("conflict")
            .HasMaxLength(IngestionProposalItem.ConflictMaxLength);
        builder.Property(item => item.Status).HasColumnName("status")
            .HasConversion(new IngestionItemStatusConverter()).IsRequired();
        builder.Property(item => item.PromotedEntityId).HasColumnName("promoted_entity_id");
        builder.Property(item => item.CreatedAt).HasColumnName("created_at_utc")
            .HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(item => item.UpdatedAt).HasColumnName("updated_at_utc")
            .HasColumnType("timestamp with time zone").IsRequired();
        builder.HasOne<IngestionRun>().WithMany()
            .HasForeignKey(item => item.IngestionRunId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => new { item.IngestionRunId, item.ClientRef }).IsUnique()
            .HasDatabaseName("ux_ingestion_proposal_items_run_client_ref");
    }
}

internal sealed class IngestionRunStatusConverter()
    : ValueConverter<IngestionRunStatus, string>(
        s => s.ToStorageValue(), v => IngestionStorageValues.ParseRunStatus(v));
internal sealed class IngestionItemStatusConverter()
    : ValueConverter<IngestionItemStatus, string>(
        s => s.ToStorageValue(), v => IngestionStorageValues.ParseItemStatus(v));
internal sealed class IngestionItemKindConverter()
    : ValueConverter<IngestionItemKind, string>(
        k => k.ToStorageValue(), v => IngestionStorageValues.ParseItemKind(v));
