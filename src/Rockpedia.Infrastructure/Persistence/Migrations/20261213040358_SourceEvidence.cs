using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261213040358_SourceEvidence : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "sources",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                type = table.Column<string>(type: "text", nullable: false),
                author_or_publisher = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                year = table.Column<int>(type: "integer", nullable: true),
                url = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_sources", x => x.id);
                table.CheckConstraint("ck_sources_title_length", "char_length(title) BETWEEN 1 AND 500");
                table.CheckConstraint("ck_sources_type", "type IN ('book', 'website', 'liner_notes', 'interview', 'other')");
                table.CheckConstraint("ck_sources_year", "year IS NULL OR year BETWEEN 1000 AND 2100");
            });

        migrationBuilder.CreateTable(
            name: "evidence",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                source_id = table.Column<Guid>(type: "uuid", nullable: false),
                line_up_member_id = table.Column<Guid>(type: "uuid", nullable: true),
                title_credit_id = table.Column<Guid>(type: "uuid", nullable: true),
                song_credit_id = table.Column<Guid>(type: "uuid", nullable: true),
                recording_credit_id = table.Column<Guid>(type: "uuid", nullable: true),
                person_activity_period_id = table.Column<Guid>(type: "uuid", nullable: true),
                note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                locator = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_evidence", x => x.id);
                table.CheckConstraint("ck_evidence_exactly_one_target", "(CASE WHEN line_up_member_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN title_credit_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN song_credit_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN recording_credit_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN person_activity_period_id IS NOT NULL THEN 1 ELSE 0 END) = 1");
                table.CheckConstraint("ck_evidence_locator_length", "locator IS NULL OR char_length(locator) BETWEEN 1 AND 200");
                table.CheckConstraint("ck_evidence_note_length", "note IS NULL OR char_length(note) BETWEEN 1 AND 1000");
                table.ForeignKey(
                    name: "FK_evidence_line_up_members_line_up_member_id",
                    column: x => x.line_up_member_id,
                    principalTable: "line_up_members",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_evidence_person_activity_periods_person_activity_period_id",
                    column: x => x.person_activity_period_id,
                    principalTable: "person_activity_periods",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_evidence_recording_credits_recording_credit_id",
                    column: x => x.recording_credit_id,
                    principalTable: "recording_credits",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_evidence_song_credits_song_credit_id",
                    column: x => x.song_credit_id,
                    principalTable: "song_credits",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_evidence_sources_source_id",
                    column: x => x.source_id,
                    principalTable: "sources",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_evidence_title_credits_title_credit_id",
                    column: x => x.title_credit_id,
                    principalTable: "title_credits",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_evidence_line_up_member_id",
            table: "evidence",
            column: "line_up_member_id");

        migrationBuilder.CreateIndex(
            name: "ix_evidence_person_activity_period_id",
            table: "evidence",
            column: "person_activity_period_id");

        migrationBuilder.CreateIndex(
            name: "ix_evidence_recording_credit_id",
            table: "evidence",
            column: "recording_credit_id");

        migrationBuilder.CreateIndex(
            name: "ix_evidence_song_credit_id",
            table: "evidence",
            column: "song_credit_id");

        migrationBuilder.CreateIndex(
            name: "ix_evidence_source_id",
            table: "evidence",
            column: "source_id");

        migrationBuilder.CreateIndex(
            name: "ix_evidence_title_credit_id",
            table: "evidence",
            column: "title_credit_id");

        migrationBuilder.CreateIndex(
            name: "ix_sources_title",
            table: "sources",
            column: "title");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "evidence");

        migrationBuilder.DropTable(
            name: "sources");
    }
}
