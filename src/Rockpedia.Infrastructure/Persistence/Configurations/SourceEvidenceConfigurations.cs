using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Catalog;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

/// <summary>
/// Source/Evidence persistence (owner-approved design, 2026-12-13). Same
/// physical conventions as the catalog (P1-A): UUIDv7 keys, snake_case
/// English names, soft-delete, RESTRICT foreign keys, xmin concurrency.
/// Evidence keeps exactly one target foreign key (check constraint), so
/// every supported fact has real referential integrity.
/// </summary>
internal sealed class SourceConfiguration : IEntityTypeConfiguration<Source>
{
    public void Configure(EntityTypeBuilder<Source> builder)
    {
        AssociationConfiguration.Configure(builder, "sources");
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_sources_type",
                "type IN ('book', 'website', 'liner_notes', 'interview', 'other')");
            table.HasCheckConstraint(
                "ck_sources_title_length",
                $"char_length(title) BETWEEN 1 AND {Source.TitleMaxLength}");
            table.HasCheckConstraint(
                "ck_sources_year",
                $"year IS NULL OR year BETWEEN {Source.MinYear} AND {Source.MaxYear}");
        });
        builder.Property(source => source.Title)
            .HasColumnName("title")
            .HasMaxLength(Source.TitleMaxLength)
            .IsRequired();
        builder.Property(source => source.Type)
            .HasColumnName("type")
            .HasConversion(new SourceTypeConverter())
            .IsRequired();
        builder.Property(source => source.AuthorOrPublisher)
            .HasColumnName("author_or_publisher")
            .HasMaxLength(Source.AuthorOrPublisherMaxLength);
        builder.Property(source => source.Year).HasColumnName("year");
        builder.Property(source => source.Url)
            .HasColumnName("url")
            .HasMaxLength(Source.UrlMaxLength);
        builder.Property(source => source.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true)
            .IsRequired();
        builder.HasIndex(source => source.Title)
            .HasDatabaseName("ix_sources_title");
    }
}

internal sealed class EvidenceConfiguration : IEntityTypeConfiguration<Evidence>
{
    public void Configure(EntityTypeBuilder<Evidence> builder)
    {
        AssociationConfiguration.Configure(builder, "evidence");
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_evidence_exactly_one_target",
                "(CASE WHEN line_up_member_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN title_credit_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN song_credit_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN recording_credit_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN person_activity_period_id IS NOT NULL THEN 1 ELSE 0 END) = 1");
            table.HasCheckConstraint(
                "ck_evidence_note_length",
                $"note IS NULL OR char_length(note) BETWEEN 1 AND {Evidence.NoteMaxLength}");
            table.HasCheckConstraint(
                "ck_evidence_locator_length",
                $"locator IS NULL OR char_length(locator) BETWEEN 1 AND {Evidence.LocatorMaxLength}");
        });
        builder.Property(evidence => evidence.SourceId)
            .HasColumnName("source_id").IsRequired();
        builder.Property(evidence => evidence.LineUpMemberId)
            .HasColumnName("line_up_member_id");
        builder.Property(evidence => evidence.TitleCreditId)
            .HasColumnName("title_credit_id");
        builder.Property(evidence => evidence.SongCreditId)
            .HasColumnName("song_credit_id");
        builder.Property(evidence => evidence.RecordingCreditId)
            .HasColumnName("recording_credit_id");
        builder.Property(evidence => evidence.PersonActivityPeriodId)
            .HasColumnName("person_activity_period_id");
        builder.Property(evidence => evidence.Note)
            .HasColumnName("note")
            .HasMaxLength(Evidence.NoteMaxLength);
        builder.Property(evidence => evidence.Locator)
            .HasColumnName("locator")
            .HasMaxLength(Evidence.LocatorMaxLength);
        builder.Ignore(evidence => evidence.TargetType);
        builder.Ignore(evidence => evidence.TargetId);
        builder.HasOne<Source>()
            .WithMany()
            .HasForeignKey(evidence => evidence.SourceId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LineUpMember>()
            .WithMany()
            .HasForeignKey(evidence => evidence.LineUpMemberId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TitleCredit>()
            .WithMany()
            .HasForeignKey(evidence => evidence.TitleCreditId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<SongCredit>()
            .WithMany()
            .HasForeignKey(evidence => evidence.SongCreditId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<RecordingCredit>()
            .WithMany()
            .HasForeignKey(evidence => evidence.RecordingCreditId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PersonActivityPeriod>()
            .WithMany()
            .HasForeignKey(evidence => evidence.PersonActivityPeriodId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(evidence => evidence.SourceId)
            .HasDatabaseName("ix_evidence_source_id");
        builder.HasIndex(evidence => evidence.LineUpMemberId)
            .HasDatabaseName("ix_evidence_line_up_member_id");
        builder.HasIndex(evidence => evidence.TitleCreditId)
            .HasDatabaseName("ix_evidence_title_credit_id");
        builder.HasIndex(evidence => evidence.SongCreditId)
            .HasDatabaseName("ix_evidence_song_credit_id");
        builder.HasIndex(evidence => evidence.RecordingCreditId)
            .HasDatabaseName("ix_evidence_recording_credit_id");
        builder.HasIndex(evidence => evidence.PersonActivityPeriodId)
            .HasDatabaseName("ix_evidence_person_activity_period_id");
    }
}
