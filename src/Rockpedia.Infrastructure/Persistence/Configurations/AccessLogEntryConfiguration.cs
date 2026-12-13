using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Auditing;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

/// <summary>
/// Q10 access-log table, beside the Q9 audit table in the <c>audit</c>
/// schema. Append-only; retention/anonymization jobs and restricted
/// database privileges are final-phase hardening.
/// </summary>
internal sealed class AccessLogEntryConfiguration : IEntityTypeConfiguration<AccessLogEntry>
{
    public void Configure(EntityTypeBuilder<AccessLogEntry> builder)
    {
        builder.ToTable("access_logs", "audit", table =>
        {
            table.HasCheckConstraint(
                "ck_access_logs_status_code", "status_code BETWEEN 100 AND 599");
            table.HasCheckConstraint(
                "ck_access_logs_duration", "duration_milliseconds >= 0");
        });

        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(entry => entry.OccurredAtUtc)
            .HasColumnName("occurred_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.Property(entry => entry.Method)
            .HasColumnName("method").HasMaxLength(16).IsRequired();
        builder.Property(entry => entry.PathTemplate)
            .HasColumnName("path_template").HasMaxLength(512).IsRequired();
        builder.Property(entry => entry.StatusCode).HasColumnName("status_code").IsRequired();
        builder.Property(entry => entry.DurationMilliseconds)
            .HasColumnName("duration_milliseconds").IsRequired();
        builder.Property(entry => entry.ActorType).HasColumnName("actor_type").HasMaxLength(64);
        builder.Property(entry => entry.ActorId).HasColumnName("actor_id").HasMaxLength(256);
        builder.Property(entry => entry.ResolvedIp).HasColumnName("resolved_ip").HasMaxLength(64);
        builder.Property(entry => entry.ForwardedForRaw)
            .HasColumnName("forwarded_for_raw").HasMaxLength(1024);
        builder.Property(entry => entry.UserAgent).HasColumnName("user_agent").HasMaxLength(1024);
        builder.Property(entry => entry.Referer).HasColumnName("referer").HasMaxLength(1024);
        builder.Property(entry => entry.CorrelationId).HasColumnName("correlation_id");

        builder.HasIndex(entry => entry.OccurredAtUtc)
            .HasDatabaseName("ix_access_logs_occurred_at");
        builder.HasIndex(entry => new { entry.PathTemplate, entry.OccurredAtUtc })
            .HasDatabaseName("ix_access_logs_path_time");
        builder.HasIndex(entry => new { entry.StatusCode, entry.OccurredAtUtc })
            .HasDatabaseName("ix_access_logs_status_time");
    }
}
