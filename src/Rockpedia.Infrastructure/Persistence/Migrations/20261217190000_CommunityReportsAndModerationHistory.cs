using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations;

[DbContext(typeof(CatalogDbContext))]
[Migration("20261217190000_CommunityReportsAndModerationHistory")]
public sealed class CommunityReportsAndModerationHistory : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE comment_moderation_actions (
                id uuid NOT NULL,
                created_at_utc timestamp with time zone NOT NULL,
                comment_id uuid NOT NULL,
                action text NOT NULL,
                reason text NOT NULL,
                actor_id character varying(200) NOT NULL,
                reason_details character varying(1000) NULL,
                CONSTRAINT pk_comment_moderation_actions PRIMARY KEY (id),
                CONSTRAINT ak_comment_moderation_actions_id_comment_id UNIQUE (id, comment_id),
                CONSTRAINT ck_comment_moderation_actions_action
                    CHECK (action IN ('hide', 'remove', 'restore')),
                CONSTRAINT ck_comment_moderation_actions_reason
                    CHECK (reason IN ('spam_or_advertising', 'harassment_or_abuse',
                        'hate_or_discrimination', 'personal_or_sensitive_information',
                        'off_topic_or_disruptive', 'copyright_or_attribution', 'other')),
                CONSTRAINT ck_comment_moderation_actions_actor_id_length
                    CHECK (char_length(actor_id) BETWEEN 1 AND 200),
                CONSTRAINT ck_comment_moderation_actions_reason_details_length
                    CHECK (reason_details IS NULL OR char_length(reason_details) <= 1000),
                CONSTRAINT fk_comment_moderation_actions_comments_comment_id
                    FOREIGN KEY (comment_id) REFERENCES comments (id) ON DELETE RESTRICT
            );

            CREATE INDEX ix_comment_moderation_actions_comment_created
                ON comment_moderation_actions (comment_id, created_at_utc);
            CREATE INDEX ix_comment_moderation_actions_actor_created
                ON comment_moderation_actions (actor_id, created_at_utc);

            CREATE TABLE comment_reports (
                id uuid NOT NULL,
                created_at_utc timestamp with time zone NOT NULL,
                updated_at_utc timestamp with time zone NOT NULL,
                reporter_user_id uuid NOT NULL,
                comment_id uuid NOT NULL,
                reason text NOT NULL,
                explanation character varying(2000) NULL,
                status text NOT NULL,
                moderation_action_id uuid NULL,
                duplicate_of_report_id uuid NULL,
                resolution_summary character varying(2000) NULL,
                reviewed_at_utc timestamp with time zone NULL,
                reconsideration_requested_at_utc timestamp with time zone NULL,
                reconsideration_evidence character varying(2000) NULL,
                CONSTRAINT pk_comment_reports PRIMARY KEY (id),
                CONSTRAINT ak_comment_reports_id_comment_id UNIQUE (id, comment_id),
                CONSTRAINT ck_comment_reports_status
                    CHECK (status IN ('submitted', 'under_review', 'action_taken',
                        'no_action', 'duplicate', 'closed')),
                CONSTRAINT ck_comment_reports_reason
                    CHECK (reason IN ('spam_or_advertising', 'harassment_or_abuse',
                        'hate_or_discrimination', 'personal_or_sensitive_information',
                        'off_topic_or_disruptive', 'copyright_or_attribution', 'other')),
                CONSTRAINT ck_comment_reports_explanation_length
                    CHECK (explanation IS NULL OR char_length(explanation) <= 2000),
                CONSTRAINT ck_comment_reports_resolution_summary_length
                    CHECK (resolution_summary IS NULL OR char_length(resolution_summary) <= 2000),
                CONSTRAINT ck_comment_reports_reconsideration_evidence_length
                    CHECK (reconsideration_evidence IS NULL OR char_length(reconsideration_evidence) <= 2000),
                CONSTRAINT ck_comment_reports_duplicate_not_self
                    CHECK (duplicate_of_report_id IS NULL OR duplicate_of_report_id <> id),
                CONSTRAINT ck_comment_reports_duplicate_status_link
                    CHECK (status <> 'duplicate' OR duplicate_of_report_id IS NOT NULL),
                CONSTRAINT ck_comment_reports_resolution_required
                    CHECK (status NOT IN ('action_taken', 'no_action') OR resolution_summary IS NOT NULL),
                CONSTRAINT ck_comment_reports_action_status_link
                    CHECK (status <> 'action_taken' OR moderation_action_id IS NOT NULL),
                CONSTRAINT fk_comment_reports_users_reporter_user_id
                    FOREIGN KEY (reporter_user_id) REFERENCES users (id) ON DELETE RESTRICT,
                CONSTRAINT fk_comment_reports_comments_comment_id
                    FOREIGN KEY (comment_id) REFERENCES comments (id) ON DELETE RESTRICT,
                CONSTRAINT fk_comment_reports_comment_moderation_actions_action_comment
                    FOREIGN KEY (moderation_action_id, comment_id)
                    REFERENCES comment_moderation_actions (id, comment_id) ON DELETE RESTRICT,
                CONSTRAINT fk_comment_reports_comment_reports_duplicate_comment
                    FOREIGN KEY (duplicate_of_report_id, comment_id)
                    REFERENCES comment_reports (id, comment_id) ON DELETE RESTRICT
            );

            CREATE INDEX ix_comment_reports_reporter_created
                ON comment_reports (reporter_user_id, created_at_utc);
            CREATE INDEX ix_comment_reports_comment_created
                ON comment_reports (comment_id, created_at_utc);
            CREATE INDEX ix_comment_reports_status_created
                ON comment_reports (status, created_at_utc);
            CREATE INDEX ix_comment_reports_moderation_action_comment
                ON comment_reports (moderation_action_id, comment_id);
            CREATE INDEX ix_comment_reports_duplicate_comment
                ON comment_reports (duplicate_of_report_id, comment_id);

            CREATE TABLE comment_report_review_actions (
                id uuid NOT NULL,
                created_at_utc timestamp with time zone NOT NULL,
                report_id uuid NOT NULL,
                from_status text NOT NULL,
                to_status text NOT NULL,
                actor_id character varying(200) NOT NULL,
                resolution_summary character varying(2000) NULL,
                internal_note text NULL,
                CONSTRAINT pk_comment_report_review_actions PRIMARY KEY (id),
                CONSTRAINT ck_comment_report_review_actions_from_status
                    CHECK (from_status IN ('submitted', 'under_review')),
                CONSTRAINT ck_comment_report_review_actions_to_status
                    CHECK (to_status IN ('under_review', 'action_taken', 'no_action', 'duplicate', 'closed')),
                CONSTRAINT ck_comment_report_review_actions_status_transition
                    CHECK (from_status <> to_status),
                CONSTRAINT ck_comment_report_review_actions_resolution_required
                    CHECK (to_status NOT IN ('action_taken', 'no_action') OR resolution_summary IS NOT NULL),
                CONSTRAINT ck_comment_report_review_actions_actor_id_length
                    CHECK (char_length(actor_id) BETWEEN 1 AND 200),
                CONSTRAINT ck_comment_report_review_actions_resolution_summary_length
                    CHECK (resolution_summary IS NULL OR char_length(resolution_summary) <= 2000),
                CONSTRAINT fk_comment_report_review_actions_comment_reports_report_id
                    FOREIGN KEY (report_id) REFERENCES comment_reports (id) ON DELETE RESTRICT
            );

            CREATE INDEX ix_comment_report_review_actions_report_created
                ON comment_report_review_actions (report_id, created_at_utc);

            CREATE TABLE catalog_information_reports (
                id uuid NOT NULL,
                created_at_utc timestamp with time zone NOT NULL,
                updated_at_utc timestamp with time zone NOT NULL,
                reporter_user_id uuid NOT NULL,
                artist_id uuid NULL,
                person_id uuid NULL,
                title_id uuid NULL,
                song_id uuid NULL,
                line_up_id uuid NULL,
                line_up_member_id uuid NULL,
                title_credit_id uuid NULL,
                song_credit_id uuid NULL,
                release_id uuid NULL,
                release_medium_id uuid NULL,
                track_id uuid NULL,
                recording_id uuid NULL,
                recording_version_id uuid NULL,
                target_type text GENERATED ALWAYS AS (
                    CASE
                        WHEN artist_id IS NOT NULL THEN 'artist'
                        WHEN person_id IS NOT NULL THEN 'person'
                        WHEN title_id IS NOT NULL THEN 'title'
                        WHEN song_id IS NOT NULL THEN 'song'
                        WHEN line_up_id IS NOT NULL THEN 'line_up'
                        WHEN line_up_member_id IS NOT NULL THEN 'line_up_member'
                        WHEN title_credit_id IS NOT NULL THEN 'title_credit'
                        WHEN song_credit_id IS NOT NULL THEN 'song_credit'
                        WHEN release_id IS NOT NULL THEN 'release'
                        WHEN release_medium_id IS NOT NULL THEN 'release_medium'
                        WHEN track_id IS NOT NULL THEN 'track'
                        WHEN recording_id IS NOT NULL THEN 'recording'
                        WHEN recording_version_id IS NOT NULL THEN 'recording_version'
                    END
                ) STORED,
                target_id uuid GENERATED ALWAYS AS (
                    COALESCE(artist_id, person_id, title_id, song_id, line_up_id,
                        line_up_member_id, title_credit_id, song_credit_id, release_id,
                        release_medium_id, track_id, recording_id, recording_version_id)
                ) STORED,
                reason text NOT NULL,
                field_key character varying(200) NULL,
                explanation character varying(2000) NOT NULL,
                suggested_correction character varying(2000) NULL,
                details character varying(1000) NULL,
                status text NOT NULL,
                duplicate_of_report_id uuid NULL,
                catalog_edit_audit_event_id uuid NULL,
                resolution_summary character varying(2000) NULL,
                reviewed_at_utc timestamp with time zone NULL,
                reconsideration_requested_at_utc timestamp with time zone NULL,
                reconsideration_evidence character varying(2000) NULL,
                CONSTRAINT pk_catalog_information_reports PRIMARY KEY (id),
                CONSTRAINT ak_catalog_information_reports_id_target
                    UNIQUE (id, target_type, target_id),
                CONSTRAINT ck_catalog_information_reports_exactly_one_target
                    CHECK ((CASE WHEN artist_id IS NOT NULL THEN 1 ELSE 0 END +
                        CASE WHEN person_id IS NOT NULL THEN 1 ELSE 0 END +
                        CASE WHEN title_id IS NOT NULL THEN 1 ELSE 0 END +
                        CASE WHEN song_id IS NOT NULL THEN 1 ELSE 0 END +
                        CASE WHEN line_up_id IS NOT NULL THEN 1 ELSE 0 END +
                        CASE WHEN line_up_member_id IS NOT NULL THEN 1 ELSE 0 END +
                        CASE WHEN title_credit_id IS NOT NULL THEN 1 ELSE 0 END +
                        CASE WHEN song_credit_id IS NOT NULL THEN 1 ELSE 0 END +
                        CASE WHEN release_id IS NOT NULL THEN 1 ELSE 0 END +
                        CASE WHEN release_medium_id IS NOT NULL THEN 1 ELSE 0 END +
                        CASE WHEN track_id IS NOT NULL THEN 1 ELSE 0 END +
                        CASE WHEN recording_id IS NOT NULL THEN 1 ELSE 0 END +
                        CASE WHEN recording_version_id IS NOT NULL THEN 1 ELSE 0 END) = 1),
                CONSTRAINT ck_catalog_information_reports_status
                    CHECK (status IN ('submitted', 'under_review', 'accepted_for_correction',
                        'corrected', 'not_substantiated', 'duplicate', 'unable_to_verify', 'out_of_scope', 'closed')),
                CONSTRAINT ck_catalog_information_reports_reason
                    CHECK (reason IN ('incorrect_information', 'missing_information', 'duplicate_record',
                        'incorrect_relationship', 'outdated_information', 'other')),
                CONSTRAINT ck_catalog_information_reports_field_key_length
                    CHECK (field_key IS NULL OR char_length(field_key) <= 200),
                CONSTRAINT ck_catalog_information_reports_explanation_length
                    CHECK (char_length(explanation) BETWEEN 1 AND 2000),
                CONSTRAINT ck_catalog_information_reports_suggested_correction_length
                    CHECK (suggested_correction IS NULL OR char_length(suggested_correction) <= 2000),
                CONSTRAINT ck_catalog_information_reports_details_length
                    CHECK (details IS NULL OR char_length(details) <= 1000),
                CONSTRAINT ck_catalog_information_reports_resolution_summary_length
                    CHECK (resolution_summary IS NULL OR char_length(resolution_summary) <= 2000),
                CONSTRAINT ck_catalog_information_reports_reconsideration_evidence_length
                    CHECK (reconsideration_evidence IS NULL OR char_length(reconsideration_evidence) <= 2000),
                CONSTRAINT ck_catalog_information_reports_duplicate_not_self
                    CHECK (duplicate_of_report_id IS NULL OR duplicate_of_report_id <> id),
                CONSTRAINT ck_catalog_information_reports_duplicate_status_link
                    CHECK (status <> 'duplicate' OR duplicate_of_report_id IS NOT NULL),
                CONSTRAINT ck_catalog_information_reports_resolution_required
                    CHECK (status NOT IN ('accepted_for_correction', 'corrected', 'not_substantiated',
                        'unable_to_verify', 'out_of_scope') OR resolution_summary IS NOT NULL),
                CONSTRAINT ck_catalog_information_reports_corrected_audit_link
                    CHECK (status <> 'corrected' OR catalog_edit_audit_event_id IS NOT NULL),
                CONSTRAINT fk_catalog_information_reports_users_reporter_user_id
                    FOREIGN KEY (reporter_user_id) REFERENCES users (id) ON DELETE RESTRICT,
                CONSTRAINT fk_catalog_information_reports_artists_artist_id
                    FOREIGN KEY (artist_id) REFERENCES artists (id) ON DELETE RESTRICT,
                CONSTRAINT fk_catalog_information_reports_persons_person_id
                    FOREIGN KEY (person_id) REFERENCES persons (id) ON DELETE RESTRICT,
                CONSTRAINT fk_catalog_information_reports_titles_title_id
                    FOREIGN KEY (title_id) REFERENCES titles (id) ON DELETE RESTRICT,
                CONSTRAINT fk_catalog_information_reports_songs_song_id
                    FOREIGN KEY (song_id) REFERENCES songs (id) ON DELETE RESTRICT,
                CONSTRAINT fk_catalog_information_reports_line_ups_line_up_id
                    FOREIGN KEY (line_up_id) REFERENCES line_ups (id) ON DELETE RESTRICT,
                CONSTRAINT fk_catalog_information_reports_line_up_members_line_up_member_id
                    FOREIGN KEY (line_up_member_id) REFERENCES line_up_members (id) ON DELETE RESTRICT,
                CONSTRAINT fk_catalog_information_reports_title_credits_title_credit_id
                    FOREIGN KEY (title_credit_id) REFERENCES title_credits (id) ON DELETE RESTRICT,
                CONSTRAINT fk_catalog_information_reports_song_credits_song_credit_id
                    FOREIGN KEY (song_credit_id) REFERENCES song_credits (id) ON DELETE RESTRICT,
                CONSTRAINT fk_catalog_information_reports_releases_release_id
                    FOREIGN KEY (release_id) REFERENCES releases (id) ON DELETE RESTRICT,
                CONSTRAINT fk_catalog_information_reports_release_media_release_medium_id
                    FOREIGN KEY (release_medium_id) REFERENCES release_media (id) ON DELETE RESTRICT,
                CONSTRAINT fk_catalog_information_reports_tracks_track_id
                    FOREIGN KEY (track_id) REFERENCES tracks (id) ON DELETE RESTRICT,
                CONSTRAINT fk_catalog_information_reports_recordings_recording_id
                    FOREIGN KEY (recording_id) REFERENCES recordings (id) ON DELETE RESTRICT,
                CONSTRAINT fk_catalog_information_reports_recording_versions_recording_version_id
                    FOREIGN KEY (recording_version_id) REFERENCES recording_versions (id) ON DELETE RESTRICT,
                CONSTRAINT fk_catalog_information_reports_catalog_information_reports_duplicate
                    FOREIGN KEY (duplicate_of_report_id, target_type, target_id)
                    REFERENCES catalog_information_reports (id, target_type, target_id) ON DELETE RESTRICT,
                CONSTRAINT fk_catalog_information_reports_audit_events_catalog_edit
                    FOREIGN KEY (catalog_edit_audit_event_id) REFERENCES audit.audit_events (id) ON DELETE RESTRICT
            );

            CREATE INDEX ix_catalog_information_reports_artist_id ON catalog_information_reports (artist_id);
            CREATE INDEX ix_catalog_information_reports_person_id ON catalog_information_reports (person_id);
            CREATE INDEX ix_catalog_information_reports_title_id ON catalog_information_reports (title_id);
            CREATE INDEX ix_catalog_information_reports_song_id ON catalog_information_reports (song_id);
            CREATE INDEX ix_catalog_information_reports_line_up_id ON catalog_information_reports (line_up_id);
            CREATE INDEX ix_catalog_information_reports_line_up_member_id ON catalog_information_reports (line_up_member_id);
            CREATE INDEX ix_catalog_information_reports_title_credit_id ON catalog_information_reports (title_credit_id);
            CREATE INDEX ix_catalog_information_reports_song_credit_id ON catalog_information_reports (song_credit_id);
            CREATE INDEX ix_catalog_information_reports_release_id ON catalog_information_reports (release_id);
            CREATE INDEX ix_catalog_information_reports_release_medium_id ON catalog_information_reports (release_medium_id);
            CREATE INDEX ix_catalog_information_reports_track_id ON catalog_information_reports (track_id);
            CREATE INDEX ix_catalog_information_reports_recording_id ON catalog_information_reports (recording_id);
            CREATE INDEX ix_catalog_information_reports_recording_version_id ON catalog_information_reports (recording_version_id);
            CREATE INDEX ix_catalog_information_reports_reporter_created ON catalog_information_reports (reporter_user_id, created_at_utc);
            CREATE INDEX ix_catalog_information_reports_status_created ON catalog_information_reports (status, created_at_utc);
            CREATE INDEX ix_catalog_information_reports_duplicate_of_report_id ON catalog_information_reports (duplicate_of_report_id);
            CREATE INDEX ix_catalog_information_reports_catalog_edit_audit_event_id ON catalog_information_reports (catalog_edit_audit_event_id);

            CREATE TABLE catalog_information_report_review_actions (
                id uuid NOT NULL,
                created_at_utc timestamp with time zone NOT NULL,
                report_id uuid NOT NULL,
                from_status text NOT NULL,
                to_status text NOT NULL,
                actor_id character varying(200) NOT NULL,
                resolution_summary character varying(2000) NULL,
                internal_note text NULL,
                CONSTRAINT pk_catalog_information_report_review_actions PRIMARY KEY (id),
                CONSTRAINT ck_catalog_information_report_review_actions_from_status
                    CHECK (from_status IN ('submitted', 'under_review', 'accepted_for_correction')),
                CONSTRAINT ck_catalog_information_report_review_actions_to_status
                    CHECK (to_status IN ('under_review', 'accepted_for_correction', 'corrected',
                        'not_substantiated', 'duplicate', 'unable_to_verify', 'out_of_scope', 'closed')),
                CONSTRAINT ck_catalog_information_report_review_actions_status_transition
                    CHECK (from_status <> to_status),
                CONSTRAINT ck_catalog_information_report_review_actions_correction_transition
                    CHECK ((from_status = 'accepted_for_correction') = (to_status = 'corrected')),
                CONSTRAINT ck_catalog_information_report_review_actions_resolution_required
                    CHECK (to_status NOT IN ('accepted_for_correction', 'corrected', 'not_substantiated',
                        'unable_to_verify', 'out_of_scope') OR resolution_summary IS NOT NULL),
                CONSTRAINT ck_catalog_information_report_review_actions_actor_id_length
                    CHECK (char_length(actor_id) BETWEEN 1 AND 200),
                CONSTRAINT ck_catalog_information_report_review_actions_resolution_summary_length
                    CHECK (resolution_summary IS NULL OR char_length(resolution_summary) <= 2000),
                CONSTRAINT fk_catalog_information_report_review_actions_catalog_information_reports_report_id
                    FOREIGN KEY (report_id) REFERENCES catalog_information_reports (id) ON DELETE RESTRICT
            );

            CREATE INDEX ix_catalog_information_report_review_actions_report_created
                ON catalog_information_report_review_actions (report_id, created_at_utc);

            CREATE OR REPLACE FUNCTION reject_community_history_mutation()
            RETURNS trigger
            LANGUAGE plpgsql
            AS $$
            BEGIN
                RAISE EXCEPTION 'Community moderation and report history is append-only.';
            END;
            $$;

            CREATE TRIGGER tr_comment_moderation_actions_append_only
                BEFORE UPDATE OR DELETE ON comment_moderation_actions
                FOR EACH ROW EXECUTE FUNCTION reject_community_history_mutation();
            CREATE TRIGGER tr_comment_report_review_actions_append_only
                BEFORE UPDATE OR DELETE ON comment_report_review_actions
                FOR EACH ROW EXECUTE FUNCTION reject_community_history_mutation();
            CREATE TRIGGER tr_catalog_information_report_review_actions_append_only
                BEFORE UPDATE OR DELETE ON catalog_information_report_review_actions
                FOR EACH ROW EXECUTE FUNCTION reject_community_history_mutation();
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP TRIGGER IF EXISTS tr_catalog_information_report_review_actions_append_only
                ON catalog_information_report_review_actions;
            DROP TRIGGER IF EXISTS tr_comment_report_review_actions_append_only
                ON comment_report_review_actions;
            DROP TRIGGER IF EXISTS tr_comment_moderation_actions_append_only
                ON comment_moderation_actions;
            DROP FUNCTION IF EXISTS reject_community_history_mutation();

            DROP TABLE IF EXISTS catalog_information_report_review_actions;
            DROP TABLE IF EXISTS catalog_information_reports;
            DROP TABLE IF EXISTS comment_report_review_actions;
            DROP TABLE IF EXISTS comment_reports;
            DROP TABLE IF EXISTS comment_moderation_actions;
            """);
    }
}
