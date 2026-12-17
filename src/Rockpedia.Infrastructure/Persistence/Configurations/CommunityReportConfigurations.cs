using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Community;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

internal static class CommunityReportRecordConfiguration
{
    public static void Configure<TEntity>(
        EntityTypeBuilder<TEntity> builder, string tableName)
        where TEntity : class
    {
        builder.ToTable(tableName);
        CatalogEntityConfiguration.ConfigureConcurrencyToken(builder);
        builder.HasKey("Id");
        builder.Property<Guid>("Id").HasColumnName("id").ValueGeneratedNever();
        builder.Property<DateTimeOffset>("CreatedAt")
            .HasColumnName("created_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
    }

    public static void ConfigureMutableReport<TEntity>(
        EntityTypeBuilder<TEntity> builder, string tableName)
        where TEntity : class
    {
        Configure(builder, tableName);
        builder.Property<DateTimeOffset>("UpdatedAt")
            .HasColumnName("updated_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
    }
}

internal sealed class CommentModerationActionConfiguration
    : IEntityTypeConfiguration<CommentModerationAction>
{
    public void Configure(EntityTypeBuilder<CommentModerationAction> builder)
    {
        CommunityReportRecordConfiguration.Configure(builder, "comment_moderation_actions");
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_comment_moderation_actions_action",
                "action IN ('hide', 'remove', 'restore')");
            table.HasCheckConstraint(
                "ck_comment_moderation_actions_reason",
                "reason IN ('spam_or_advertising', 'harassment_or_abuse', " +
                "'hate_or_discrimination', 'personal_or_sensitive_information', " +
                "'off_topic_or_disruptive', 'copyright_or_attribution', 'other')");
            table.HasCheckConstraint(
                "ck_comment_moderation_actions_actor_id_length",
                "char_length(actor_id) BETWEEN 1 AND 200");
            table.HasCheckConstraint(
                "ck_comment_moderation_actions_reason_details_length",
                "reason_details IS NULL OR char_length(reason_details) <= 1000");
        });
        builder.Property(x => x.CommentId).HasColumnName("comment_id").IsRequired();
        builder.Property(x => x.Action).HasColumnName("action")
            .HasConversion(new CommentModerationActionTypeConverter()).IsRequired();
        builder.Property(x => x.Reason).HasColumnName("reason")
            .HasConversion(new CommentModerationReasonConverter()).IsRequired();
        builder.Property(x => x.ActorId).HasColumnName("actor_id")
            .HasMaxLength(CommentModerationAction.ActorIdMaxLength).IsRequired();
        builder.Property(x => x.ReasonDetails).HasColumnName("reason_details")
            .HasMaxLength(CommentModerationAction.ReasonDetailsMaxLength);
        builder.HasOne<Comment>().WithMany().HasForeignKey(x => x.CommentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasAlternateKey(x => new { x.Id, x.CommentId })
            .HasName("ak_comment_moderation_actions_id_comment_id");
        builder.HasIndex(x => new { x.CommentId, x.CreatedAt })
            .HasDatabaseName("ix_comment_moderation_actions_comment_created");
        builder.HasIndex(x => new { x.ActorId, x.CreatedAt })
            .HasDatabaseName("ix_comment_moderation_actions_actor_created");
    }
}

internal sealed class CommentReportConfiguration : IEntityTypeConfiguration<CommentReport>
{
    public void Configure(EntityTypeBuilder<CommentReport> builder)
    {
        CommunityReportRecordConfiguration.ConfigureMutableReport(builder, "comment_reports");
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_comment_reports_status",
                "status IN ('submitted', 'under_review', 'action_taken', 'no_action', 'duplicate', 'closed')");
            table.HasCheckConstraint(
                "ck_comment_reports_reason",
                "reason IN ('spam_or_advertising', 'harassment_or_abuse', " +
                "'hate_or_discrimination', 'personal_or_sensitive_information', " +
                "'off_topic_or_disruptive', 'copyright_or_attribution', 'other')");
            table.HasCheckConstraint(
                "ck_comment_reports_explanation_length",
                "explanation IS NULL OR char_length(explanation) <= 2000");
            table.HasCheckConstraint(
                "ck_comment_reports_resolution_summary_length",
                "resolution_summary IS NULL OR char_length(resolution_summary) <= 2000");
            table.HasCheckConstraint(
                "ck_comment_reports_reconsideration_evidence_length",
                "reconsideration_evidence IS NULL OR char_length(reconsideration_evidence) <= 2000");
            table.HasCheckConstraint(
                "ck_comment_reports_duplicate_not_self",
                "duplicate_of_report_id IS NULL OR duplicate_of_report_id <> id");
            table.HasCheckConstraint(
                "ck_comment_reports_duplicate_status_link",
                "(status = 'duplicate') = (duplicate_of_report_id IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_comment_reports_resolution_required",
                "status NOT IN ('action_taken', 'no_action') OR resolution_summary IS NOT NULL");
            table.HasCheckConstraint(
                "ck_comment_reports_action_status_link",
                "(status = 'action_taken') = (moderation_action_id IS NOT NULL)");
        });
        builder.Property(x => x.ReporterUserId).HasColumnName("reporter_user_id").IsRequired();
        builder.Property(x => x.CommentId).HasColumnName("comment_id").IsRequired();
        builder.Property(x => x.Reason).HasColumnName("reason")
            .HasConversion(new CommentReportReasonConverter()).IsRequired();
        builder.Property(x => x.Explanation).HasColumnName("explanation")
            .HasMaxLength(CommentReport.ExplanationMaxLength);
        builder.Property(x => x.Status).HasColumnName("status")
            .HasConversion(new CommentReportStatusConverter()).IsRequired();
        builder.Property(x => x.ModerationActionId).HasColumnName("moderation_action_id");
        builder.Property(x => x.DuplicateOfReportId).HasColumnName("duplicate_of_report_id");
        builder.Property(x => x.ResolutionSummary).HasColumnName("resolution_summary")
            .HasMaxLength(CommentReport.ResolutionSummaryMaxLength);
        builder.Property(x => x.ReviewedAt).HasColumnName("reviewed_at_utc")
            .HasColumnType("timestamp with time zone");
        builder.Property(x => x.ReconsiderationRequestedAt)
            .HasColumnName("reconsideration_requested_at_utc")
            .HasColumnType("timestamp with time zone");
        builder.Property(x => x.ReconsiderationEvidence)
            .HasColumnName("reconsideration_evidence")
            .HasMaxLength(CommentReport.ReconsiderationEvidenceMaxLength);
        builder.HasOne<LocalUser>().WithMany().HasForeignKey(x => x.ReporterUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Comment>().WithMany().HasForeignKey(x => x.CommentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasAlternateKey(x => new { x.Id, x.CommentId })
            .HasName("ak_comment_reports_id_comment_id");
        builder.HasOne<CommentModerationAction>().WithMany()
            .HasForeignKey(x => new { x.ModerationActionId, x.CommentId })
            .HasPrincipalKey(x => new { x.Id, x.CommentId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CommentReport>().WithMany()
            .HasForeignKey(x => new { x.DuplicateOfReportId, x.CommentId })
            .HasPrincipalKey(x => new { x.Id, x.CommentId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ReporterUserId, x.CreatedAt })
            .HasDatabaseName("ix_comment_reports_reporter_created");
        builder.HasIndex(x => new { x.CommentId, x.CreatedAt })
            .HasDatabaseName("ix_comment_reports_comment_created");
        builder.HasIndex(x => new { x.Status, x.CreatedAt })
            .HasDatabaseName("ix_comment_reports_status_created");
        builder.HasIndex(x => new { x.ModerationActionId, x.CommentId })
            .HasDatabaseName("ix_comment_reports_moderation_action_comment");
        builder.HasIndex(x => new { x.DuplicateOfReportId, x.CommentId })
            .HasDatabaseName("ix_comment_reports_duplicate_comment");
    }
}

internal sealed class CommentReportReviewActionConfiguration
    : IEntityTypeConfiguration<CommentReportReviewAction>
{
    public void Configure(EntityTypeBuilder<CommentReportReviewAction> builder)
    {
        CommunityReportRecordConfiguration.Configure(builder, "comment_report_review_actions");
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_comment_report_review_actions_from_status",
                "from_status IN ('submitted', 'under_review')");
            table.HasCheckConstraint(
                "ck_comment_report_review_actions_to_status",
                "to_status IN ('under_review', 'action_taken', 'no_action', 'duplicate', 'closed')");
            table.HasCheckConstraint(
                "ck_comment_report_review_actions_status_transition",
                "from_status <> to_status");
            table.HasCheckConstraint(
                "ck_comment_report_review_actions_resolution_required",
                "to_status NOT IN ('action_taken', 'no_action') OR resolution_summary IS NOT NULL");
            table.HasCheckConstraint(
                "ck_comment_report_review_actions_actor_id_length",
                "char_length(actor_id) BETWEEN 1 AND 200");
            table.HasCheckConstraint(
                "ck_comment_report_review_actions_resolution_summary_length",
                "resolution_summary IS NULL OR char_length(resolution_summary) <= 2000");
        });
        builder.Property(x => x.ReportId).HasColumnName("report_id").IsRequired();
        builder.Property(x => x.FromStatus).HasColumnName("from_status")
            .HasConversion(new CommentReportStatusConverter()).IsRequired();
        builder.Property(x => x.ToStatus).HasColumnName("to_status")
            .HasConversion(new CommentReportStatusConverter()).IsRequired();
        builder.Property(x => x.ActorId).HasColumnName("actor_id")
            .HasMaxLength(CommentReportReviewAction.ActorIdMaxLength).IsRequired();
        builder.Property(x => x.ResolutionSummary).HasColumnName("resolution_summary")
            .HasMaxLength(CommentReport.ResolutionSummaryMaxLength);
        builder.Property(x => x.InternalNote).HasColumnName("internal_note").HasColumnType("text");
        builder.HasOne<CommentReport>().WithMany().HasForeignKey(x => x.ReportId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ReportId, x.CreatedAt })
            .HasDatabaseName("ix_comment_report_review_actions_report_created");
    }
}

internal sealed class CatalogInformationReportConfiguration
    : IEntityTypeConfiguration<CatalogInformationReport>
{
    public void Configure(EntityTypeBuilder<CatalogInformationReport> builder)
    {
        CommunityReportRecordConfiguration.ConfigureMutableReport(
            builder, "catalog_information_reports");
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_catalog_information_reports_exactly_one_target",
                "(CASE WHEN artist_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN person_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN title_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN song_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN line_up_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN line_up_member_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN title_credit_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN song_credit_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN release_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN release_medium_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN track_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN recording_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN recording_version_id IS NOT NULL THEN 1 ELSE 0 END) = 1");
            table.HasCheckConstraint(
                "ck_catalog_information_reports_status",
                "status IN ('submitted', 'under_review', 'accepted_for_correction', " +
                "'corrected', 'not_substantiated', 'duplicate', 'unable_to_verify', 'out_of_scope', 'closed')");
            table.HasCheckConstraint(
                "ck_catalog_information_reports_reason",
                "reason IN ('incorrect_information', 'missing_information', 'duplicate_record', " +
                "'incorrect_relationship', 'outdated_information', 'other')");
            table.HasCheckConstraint(
                "ck_catalog_information_reports_field_key_length",
                "field_key IS NULL OR char_length(field_key) <= 200");
            table.HasCheckConstraint(
                "ck_catalog_information_reports_explanation_length",
                "char_length(explanation) BETWEEN 1 AND 2000");
            table.HasCheckConstraint(
                "ck_catalog_information_reports_suggested_correction_length",
                "suggested_correction IS NULL OR char_length(suggested_correction) <= 2000");
            table.HasCheckConstraint(
                "ck_catalog_information_reports_details_length",
                "details IS NULL OR char_length(details) <= 1000");
            table.HasCheckConstraint(
                "ck_catalog_information_reports_resolution_summary_length",
                "resolution_summary IS NULL OR char_length(resolution_summary) <= 2000");
            table.HasCheckConstraint(
                "ck_catalog_information_reports_reconsideration_evidence_length",
                "reconsideration_evidence IS NULL OR char_length(reconsideration_evidence) <= 2000");
            table.HasCheckConstraint(
                "ck_catalog_information_reports_duplicate_not_self",
                "duplicate_of_report_id IS NULL OR duplicate_of_report_id <> id");
            table.HasCheckConstraint(
                "ck_catalog_information_reports_duplicate_status_link",
                "(status = 'duplicate') = (duplicate_of_report_id IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_catalog_information_reports_resolution_required",
                "status NOT IN ('accepted_for_correction', 'corrected', 'not_substantiated', " +
                "'unable_to_verify', 'out_of_scope') OR resolution_summary IS NOT NULL");
            table.HasCheckConstraint(
                "ck_catalog_information_reports_corrected_audit_link",
                "(status = 'corrected') = (catalog_edit_audit_event_id IS NOT NULL)");
        });
        builder.Property(x => x.ReporterUserId).HasColumnName("reporter_user_id").IsRequired();
        builder.Property(x => x.ArtistId).HasColumnName("artist_id");
        builder.Property(x => x.PersonId).HasColumnName("person_id");
        builder.Property(x => x.TitleId).HasColumnName("title_id");
        builder.Property(x => x.SongId).HasColumnName("song_id");
        builder.Property(x => x.LineUpId).HasColumnName("line_up_id");
        builder.Property(x => x.LineUpMemberId).HasColumnName("line_up_member_id");
        builder.Property(x => x.TitleCreditId).HasColumnName("title_credit_id");
        builder.Property(x => x.SongCreditId).HasColumnName("song_credit_id");
        builder.Property(x => x.ReleaseId).HasColumnName("release_id");
        builder.Property(x => x.ReleaseMediumId).HasColumnName("release_medium_id");
        builder.Property(x => x.TrackId).HasColumnName("track_id");
        builder.Property(x => x.RecordingId).HasColumnName("recording_id");
        builder.Property(x => x.RecordingVersionId).HasColumnName("recording_version_id");
        builder.Property(x => x.Reason).HasColumnName("reason")
            .HasConversion(new CatalogInformationReportReasonConverter()).IsRequired();
        builder.Property(x => x.FieldKey).HasColumnName("field_key")
            .HasMaxLength(CatalogInformationReport.FieldKeyMaxLength);
        builder.Property(x => x.Explanation).HasColumnName("explanation")
            .HasMaxLength(CatalogInformationReport.ExplanationMaxLength).IsRequired();
        builder.Property(x => x.SuggestedCorrection).HasColumnName("suggested_correction")
            .HasMaxLength(CatalogInformationReport.SuggestedCorrectionMaxLength);
        builder.Property(x => x.Details).HasColumnName("details")
            .HasMaxLength(CatalogInformationReport.DetailsMaxLength);
        builder.Property(x => x.Status).HasColumnName("status")
            .HasConversion(new CatalogInformationReportStatusConverter()).IsRequired();
        builder.Ignore(x => x.TargetType);
        builder.Ignore(x => x.TargetId);
        builder.Property(x => x.DuplicateOfReportId).HasColumnName("duplicate_of_report_id");
        builder.Property(x => x.CatalogEditAuditEventId).HasColumnName("catalog_edit_audit_event_id");
        builder.Property(x => x.ResolutionSummary).HasColumnName("resolution_summary")
            .HasMaxLength(CatalogInformationReport.ResolutionSummaryMaxLength);
        builder.Property(x => x.ReviewedAt).HasColumnName("reviewed_at_utc")
            .HasColumnType("timestamp with time zone");
        builder.Property(x => x.ReconsiderationRequestedAt)
            .HasColumnName("reconsideration_requested_at_utc")
            .HasColumnType("timestamp with time zone");
        builder.Property(x => x.ReconsiderationEvidence)
            .HasColumnName("reconsideration_evidence")
            .HasMaxLength(CatalogInformationReport.ReconsiderationEvidenceMaxLength);
        builder.HasOne<LocalUser>().WithMany().HasForeignKey(x => x.ReporterUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Artist>().WithMany().HasForeignKey(x => x.ArtistId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Person>().WithMany().HasForeignKey(x => x.PersonId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Title>().WithMany().HasForeignKey(x => x.TitleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Song>().WithMany().HasForeignKey(x => x.SongId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LineUp>().WithMany().HasForeignKey(x => x.LineUpId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LineUpMember>().WithMany().HasForeignKey(x => x.LineUpMemberId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TitleCredit>().WithMany().HasForeignKey(x => x.TitleCreditId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<SongCredit>().WithMany().HasForeignKey(x => x.SongCreditId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Release>().WithMany().HasForeignKey(x => x.ReleaseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ReleaseMedium>().WithMany().HasForeignKey(x => x.ReleaseMediumId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Track>().WithMany().HasForeignKey(x => x.TrackId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Recording>().WithMany().HasForeignKey(x => x.RecordingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<RecordingVersion>().WithMany().HasForeignKey(x => x.RecordingVersionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CatalogInformationReport>().WithMany()
            .HasForeignKey(x => x.DuplicateOfReportId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AuditEvent>().WithMany()
            .HasForeignKey(x => x.CatalogEditAuditEventId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ReporterUserId, x.CreatedAt })
            .HasDatabaseName("ix_catalog_information_reports_reporter_created");
        builder.HasIndex(x => new { x.Status, x.CreatedAt })
            .HasDatabaseName("ix_catalog_information_reports_status_created");
        builder.HasIndex(x => x.DuplicateOfReportId)
            .HasDatabaseName("ix_catalog_information_reports_duplicate_of_report_id");
        builder.HasIndex(x => x.CatalogEditAuditEventId)
            .HasDatabaseName("ix_catalog_information_reports_catalog_edit_audit_event_id");
        builder.HasIndex(x => x.ArtistId).HasDatabaseName("ix_catalog_information_reports_artist_id");
        builder.HasIndex(x => x.PersonId).HasDatabaseName("ix_catalog_information_reports_person_id");
        builder.HasIndex(x => x.TitleId).HasDatabaseName("ix_catalog_information_reports_title_id");
        builder.HasIndex(x => x.SongId).HasDatabaseName("ix_catalog_information_reports_song_id");
        builder.HasIndex(x => x.LineUpId).HasDatabaseName("ix_catalog_information_reports_line_up_id");
        builder.HasIndex(x => x.LineUpMemberId).HasDatabaseName("ix_catalog_information_reports_line_up_member_id");
        builder.HasIndex(x => x.TitleCreditId).HasDatabaseName("ix_catalog_information_reports_title_credit_id");
        builder.HasIndex(x => x.SongCreditId).HasDatabaseName("ix_catalog_information_reports_song_credit_id");
        builder.HasIndex(x => x.ReleaseId).HasDatabaseName("ix_catalog_information_reports_release_id");
        builder.HasIndex(x => x.ReleaseMediumId).HasDatabaseName("ix_catalog_information_reports_release_medium_id");
        builder.HasIndex(x => x.TrackId).HasDatabaseName("ix_catalog_information_reports_track_id");
        builder.HasIndex(x => x.RecordingId).HasDatabaseName("ix_catalog_information_reports_recording_id");
        builder.HasIndex(x => x.RecordingVersionId).HasDatabaseName("ix_catalog_information_reports_recording_version_id");
    }
}

internal sealed class CatalogInformationReportReviewActionConfiguration
    : IEntityTypeConfiguration<CatalogInformationReportReviewAction>
{
    public void Configure(EntityTypeBuilder<CatalogInformationReportReviewAction> builder)
    {
        CommunityReportRecordConfiguration.Configure(builder, "catalog_information_report_review_actions");
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_catalog_information_report_review_actions_from_status",
                "from_status IN ('submitted', 'under_review', 'accepted_for_correction')");
            table.HasCheckConstraint(
                "ck_catalog_information_report_review_actions_to_status",
                "to_status IN ('under_review', 'accepted_for_correction', 'corrected', " +
                "'not_substantiated', 'duplicate', 'unable_to_verify', 'out_of_scope', 'closed')");
            table.HasCheckConstraint(
                "ck_catalog_information_report_review_actions_status_transition",
                "from_status <> to_status");
            table.HasCheckConstraint(
                "ck_catalog_information_report_review_actions_correction_transition",
                "(from_status = 'accepted_for_correction') = (to_status = 'corrected')");
            table.HasCheckConstraint(
                "ck_catalog_information_report_review_actions_resolution_required",
                "to_status NOT IN ('accepted_for_correction', 'corrected', " +
                "'not_substantiated', 'unable_to_verify', 'out_of_scope') OR resolution_summary IS NOT NULL");
            table.HasCheckConstraint(
                "ck_catalog_information_report_review_actions_actor_id_length",
                "char_length(actor_id) BETWEEN 1 AND 200");
            table.HasCheckConstraint(
                "ck_catalog_information_report_review_actions_resolution_summary_length",
                "resolution_summary IS NULL OR char_length(resolution_summary) <= 2000");
        });
        builder.Property(x => x.ReportId).HasColumnName("report_id").IsRequired();
        builder.Property(x => x.FromStatus).HasColumnName("from_status")
            .HasConversion(new CatalogInformationReportStatusConverter()).IsRequired();
        builder.Property(x => x.ToStatus).HasColumnName("to_status")
            .HasConversion(new CatalogInformationReportStatusConverter()).IsRequired();
        builder.Property(x => x.ActorId).HasColumnName("actor_id")
            .HasMaxLength(CatalogInformationReportReviewAction.ActorIdMaxLength).IsRequired();
        builder.Property(x => x.ResolutionSummary).HasColumnName("resolution_summary")
            .HasMaxLength(CatalogInformationReport.ResolutionSummaryMaxLength);
        builder.Property(x => x.InternalNote).HasColumnName("internal_note").HasColumnType("text");
        builder.HasOne<CatalogInformationReport>().WithMany()
            .HasForeignKey(x => x.ReportId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ReportId, x.CreatedAt })
            .HasDatabaseName("ix_catalog_information_report_review_actions_report_created");
    }
}
