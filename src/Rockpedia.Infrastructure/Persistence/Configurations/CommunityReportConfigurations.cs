using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Community;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

internal sealed class CommentModerationActionConfiguration
    : IEntityTypeConfiguration<CommentModerationAction>
{
    public void Configure(EntityTypeBuilder<CommentModerationAction> builder)
    {
        builder.ToTable("comment_moderation_actions", table =>
        {
            table.HasCheckConstraint(
                "ck_comment_moderation_actions_action",
                "\"action\" IN ('Hide', 'Remove', 'Restore')");
            table.HasCheckConstraint(
                "ck_comment_moderation_actions_reason",
                "reason IN ('SpamOrAdvertising', 'HarassmentOrAbuse', 'HateOrDiscrimination', 'PersonalOrSensitiveInformation', 'OffTopicOrDisruptive', 'CopyrightOrAttribution', 'Other')");
            table.HasCheckConstraint(
                "ck_comment_moderation_actions_details_length",
                "reason_details IS NULL OR char_length(reason_details) <= 1000");
        });
        builder.HasKey(action => action.Id);
        builder.Property(action => action.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(action => action.CommentId).HasColumnName("comment_id").IsRequired();
        builder.Property(action => action.Action).HasColumnName("action").HasConversion<string>().IsRequired();
        builder.Property(action => action.Reason).HasColumnName("reason").HasConversion<string>().IsRequired();
        builder.Property(action => action.ActorId).HasColumnName("actor_id").HasMaxLength(CommentModerationAction.ActorIdMaxLength).IsRequired();
        builder.Property(action => action.ReasonDetails).HasColumnName("reason_details").HasMaxLength(CommentModerationAction.ReasonDetailsMaxLength);
        builder.Property(action => action.CreatedAt).HasColumnName("created_at_utc").HasColumnType("timestamp with time zone").IsRequired();
        builder.HasOne<Comment>().WithMany().HasForeignKey(action => action.CommentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(action => new { action.CommentId, action.CreatedAt }).HasDatabaseName("ix_comment_moderation_actions_comment_created");
    }
}

internal sealed class CommentReportConfiguration : IEntityTypeConfiguration<CommentReport>
{
    public void Configure(EntityTypeBuilder<CommentReport> builder)
    {
        builder.ToTable("comment_reports", table =>
        {
            table.HasCheckConstraint(
                "ck_comment_reports_status",
                "\"status\" IN ('Submitted', 'UnderReview', 'ActionTaken', 'NoAction', 'Duplicate', 'Closed')");
            table.HasCheckConstraint(
                "ck_comment_reports_reason",
                "reason IN ('SpamOrAdvertising', 'HarassmentOrAbuse', 'HateOrDiscrimination', 'PersonalOrSensitiveInformation', 'OffTopicOrDisruptive', 'CopyrightOrAttribution', 'Other')");
            table.HasCheckConstraint(
                "ck_comment_reports_explanation_length",
                "explanation IS NULL OR char_length(explanation) <= 2000");
            table.HasCheckConstraint(
                "ck_comment_reports_action_taken_link",
                "\"status\" <> 'ActionTaken' OR moderation_action_id IS NOT NULL");
            table.HasCheckConstraint(
                "ck_comment_reports_duplicate_link",
                "\"status\" <> 'Duplicate' OR duplicate_of_report_id IS NOT NULL");
        });
        builder.HasKey(report => report.Id);
        builder.Property(report => report.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(report => report.ReporterUserId).HasColumnName("reporter_user_id").IsRequired();
        builder.Property(report => report.CommentId).HasColumnName("comment_id").IsRequired();
        builder.Property(report => report.Reason).HasColumnName("reason").HasConversion<string>().IsRequired();
        builder.Property(report => report.Explanation).HasColumnName("explanation").HasMaxLength(CommentReport.ExplanationMaxLength);
        builder.Property(report => report.Status).HasColumnName("status").HasConversion<string>().IsRequired();
        builder.Property(report => report.ModerationActionId).HasColumnName("moderation_action_id");
        builder.Property(report => report.DuplicateOfReportId).HasColumnName("duplicate_of_report_id");
        builder.Property(report => report.ResolutionSummary).HasColumnName("resolution_summary").HasMaxLength(CommentReport.ResolutionSummaryMaxLength);
        builder.Property(report => report.ReviewedAt).HasColumnName("reviewed_at_utc").HasColumnType("timestamp with time zone");
        builder.Property(report => report.ReconsiderationRequestedAt).HasColumnName("reconsideration_requested_at_utc").HasColumnType("timestamp with time zone");
        builder.Property(report => report.ReconsiderationEvidence).HasColumnName("reconsideration_evidence").HasMaxLength(CommentReport.ReconsiderationEvidenceMaxLength);
        builder.Property(report => report.CreatedAt).HasColumnName("created_at_utc").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(report => report.UpdatedAt).HasColumnName("updated_at_utc").HasColumnType("timestamp with time zone").IsRequired();
        builder.HasOne<LocalUser>().WithMany().HasForeignKey(report => report.ReporterUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Comment>().WithMany().HasForeignKey(report => report.CommentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CommentModerationAction>().WithMany().HasForeignKey(report => report.ModerationActionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CommentReport>().WithMany().HasForeignKey(report => report.DuplicateOfReportId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(report => new { report.ReporterUserId, report.CreatedAt }).HasDatabaseName("ix_comment_reports_reporter_created");
        builder.HasIndex(report => new { report.CommentId, report.Status }).HasDatabaseName("ix_comment_reports_comment_status");
        builder.HasIndex(report => report.DuplicateOfReportId).HasDatabaseName("ix_comment_reports_duplicate_of");
    }
}

internal sealed class CatalogInformationReportConfiguration
    : IEntityTypeConfiguration<CatalogInformationReport>
{
    public void Configure(EntityTypeBuilder<CatalogInformationReport> builder)
    {
        builder.ToTable("catalog_information_reports", table =>
        {
            table.HasCheckConstraint(
                "ck_catalog_information_reports_exactly_one_target",
                "(CASE WHEN artist_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN person_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN title_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN song_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN lineup_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN lineup_member_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN title_credit_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN song_credit_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN release_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN release_medium_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN track_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN recording_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN recording_version_id IS NOT NULL THEN 1 ELSE 0 END) = 1");
            table.HasCheckConstraint(
                "ck_catalog_information_reports_status",
                "\"status\" IN ('Submitted', 'UnderReview', 'AcceptedForCorrection', 'Corrected', 'NotSubstantiated', 'Duplicate', 'UnableToVerify', 'OutOfScope', 'Closed')");
            table.HasCheckConstraint(
                "ck_catalog_information_reports_reason",
                "reason IN ('IncorrectInformation', 'MissingInformation', 'DuplicateRecord', 'IncorrectRelationship', 'OutdatedInformation', 'Other')");
            table.HasCheckConstraint(
                "ck_catalog_information_reports_corrected_link",
                "\"status\" <> 'Corrected' OR catalog_edit_audit_event_id IS NOT NULL");
            table.HasCheckConstraint(
                "ck_catalog_information_reports_duplicate_link",
                "\"status\" <> 'Duplicate' OR duplicate_of_report_id IS NOT NULL");
            table.HasCheckConstraint(
                "ck_catalog_information_reports_text_lengths",
                "char_length(explanation) BETWEEN 1 AND 2000 AND (suggested_correction IS NULL OR char_length(suggested_correction) <= 2000) AND (details IS NULL OR char_length(details) <= 1000)");
        });
        builder.HasKey(report => report.Id);
        builder.Property(report => report.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(report => report.ReporterUserId).HasColumnName("reporter_user_id").IsRequired();
        builder.Property(report => report.ArtistId).HasColumnName("artist_id");
        builder.Property(report => report.PersonId).HasColumnName("person_id");
        builder.Property(report => report.TitleId).HasColumnName("title_id");
        builder.Property(report => report.SongId).HasColumnName("song_id");
        builder.Property(report => report.LineUpId).HasColumnName("lineup_id");
        builder.Property(report => report.LineUpMemberId).HasColumnName("lineup_member_id");
        builder.Property(report => report.TitleCreditId).HasColumnName("title_credit_id");
        builder.Property(report => report.SongCreditId).HasColumnName("song_credit_id");
        builder.Property(report => report.ReleaseId).HasColumnName("release_id");
        builder.Property(report => report.ReleaseMediumId).HasColumnName("release_medium_id");
        builder.Property(report => report.TrackId).HasColumnName("track_id");
        builder.Property(report => report.RecordingId).HasColumnName("recording_id");
        builder.Property(report => report.RecordingVersionId).HasColumnName("recording_version_id");
        builder.Property(report => report.Reason).HasColumnName("reason").HasConversion<string>().IsRequired();
        builder.Property(report => report.FieldKey).HasColumnName("field_key").HasMaxLength(CatalogInformationReport.FieldKeyMaxLength);
        builder.Property(report => report.Explanation).HasColumnName("explanation").HasMaxLength(CatalogInformationReport.ExplanationMaxLength).IsRequired();
        builder.Property(report => report.SuggestedCorrection).HasColumnName("suggested_correction").HasMaxLength(CatalogInformationReport.SuggestedCorrectionMaxLength);
        builder.Property(report => report.Details).HasColumnName("details").HasMaxLength(CatalogInformationReport.DetailsMaxLength);
        builder.Property(report => report.Status).HasColumnName("status").HasConversion<string>().IsRequired();
        builder.Property(report => report.DuplicateOfReportId).HasColumnName("duplicate_of_report_id");
        builder.Property(report => report.CatalogEditAuditEventId).HasColumnName("catalog_edit_audit_event_id");
        builder.Property(report => report.ResolutionSummary).HasColumnName("resolution_summary").HasMaxLength(CatalogInformationReport.ResolutionSummaryMaxLength);
        builder.Property(report => report.ReviewedAt).HasColumnName("reviewed_at_utc").HasColumnType("timestamp with time zone");
        builder.Property(report => report.ReconsiderationRequestedAt).HasColumnName("reconsideration_requested_at_utc").HasColumnType("timestamp with time zone");
        builder.Property(report => report.ReconsiderationEvidence).HasColumnName("reconsideration_evidence").HasMaxLength(CatalogInformationReport.ReconsiderationEvidenceMaxLength);
        builder.Property(report => report.CreatedAt).HasColumnName("created_at_utc").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(report => report.UpdatedAt).HasColumnName("updated_at_utc").HasColumnType("timestamp with time zone").IsRequired();
        builder.HasOne<LocalUser>().WithMany().HasForeignKey(report => report.ReporterUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Artist>().WithMany().HasForeignKey(report => report.ArtistId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Person>().WithMany().HasForeignKey(report => report.PersonId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Title>().WithMany().HasForeignKey(report => report.TitleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Song>().WithMany().HasForeignKey(report => report.SongId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LineUp>().WithMany().HasForeignKey(report => report.LineUpId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LineUpMember>().WithMany().HasForeignKey(report => report.LineUpMemberId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TitleCredit>().WithMany().HasForeignKey(report => report.TitleCreditId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<SongCredit>().WithMany().HasForeignKey(report => report.SongCreditId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Release>().WithMany().HasForeignKey(report => report.ReleaseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ReleaseMedium>().WithMany().HasForeignKey(report => report.ReleaseMediumId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Track>().WithMany().HasForeignKey(report => report.TrackId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Recording>().WithMany().HasForeignKey(report => report.RecordingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<RecordingVersion>().WithMany().HasForeignKey(report => report.RecordingVersionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CatalogInformationReport>().WithMany().HasForeignKey(report => report.DuplicateOfReportId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AuditEvent>().WithMany().HasForeignKey(report => report.CatalogEditAuditEventId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(report => new { report.ReporterUserId, report.CreatedAt }).HasDatabaseName("ix_catalog_information_reports_reporter_created");
        builder.HasIndex(report => report.Status).HasDatabaseName("ix_catalog_information_reports_status");
        builder.HasIndex(report => report.ArtistId).HasDatabaseName("ix_catalog_information_reports_artist_id");
        builder.HasIndex(report => report.PersonId).HasDatabaseName("ix_catalog_information_reports_person_id");
        builder.HasIndex(report => report.TitleId).HasDatabaseName("ix_catalog_information_reports_title_id");
        builder.HasIndex(report => report.SongId).HasDatabaseName("ix_catalog_information_reports_song_id");
        builder.HasIndex(report => report.LineUpId).HasDatabaseName("ix_catalog_information_reports_lineup_id");
        builder.HasIndex(report => report.LineUpMemberId).HasDatabaseName("ix_catalog_information_reports_lineup_member_id");
        builder.HasIndex(report => report.TitleCreditId).HasDatabaseName("ix_catalog_information_reports_title_credit_id");
        builder.HasIndex(report => report.SongCreditId).HasDatabaseName("ix_catalog_information_reports_song_credit_id");
        builder.HasIndex(report => report.ReleaseId).HasDatabaseName("ix_catalog_information_reports_release_id");
        builder.HasIndex(report => report.ReleaseMediumId).HasDatabaseName("ix_catalog_information_reports_release_medium_id");
        builder.HasIndex(report => report.TrackId).HasDatabaseName("ix_catalog_information_reports_track_id");
        builder.HasIndex(report => report.RecordingId).HasDatabaseName("ix_catalog_information_reports_recording_id");
        builder.HasIndex(report => report.RecordingVersionId).HasDatabaseName("ix_catalog_information_reports_recording_version_id");
    }
}
