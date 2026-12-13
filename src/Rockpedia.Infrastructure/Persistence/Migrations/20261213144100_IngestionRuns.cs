using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261213144100_IngestionRuns : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ingestion_runs",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                agent_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                agent_version = table.Column<int>(type: "integer", nullable: false),
                target_type = table.Column<string>(type: "text", nullable: false),
                target_id = table.Column<Guid>(type: "uuid", nullable: false),
                target_name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                status = table.Column<string>(type: "text", nullable: false),
                actor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                error = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                started_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                completed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ingestion_runs", x => x.id);
                table.CheckConstraint("ck_ingestion_runs_agent_version", "agent_version >= 1");
                table.CheckConstraint("ck_ingestion_runs_status", "status IN ('pending', 'running', 'completed', 'failed', 'promoted', 'cancelled')");
                table.CheckConstraint("ck_ingestion_runs_target_type", "target_type IN ('artist', 'person', 'title', 'song')");
            });

        migrationBuilder.CreateTable(
            name: "ingestion_proposal_items",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                ingestion_run_id = table.Column<Guid>(type: "uuid", nullable: false),
                client_ref = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                kind = table.Column<string>(type: "text", nullable: false),
                summary = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                payload = table.Column<string>(type: "jsonb", nullable: false),
                source_title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                source_url = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                source_accessed_date = table.Column<DateOnly>(type: "date", nullable: true),
                confidence = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                duplicate_of_id = table.Column<Guid>(type: "uuid", nullable: true),
                conflict = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                status = table.Column<string>(type: "text", nullable: false),
                promoted_entity_id = table.Column<Guid>(type: "uuid", nullable: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ingestion_proposal_items", x => x.id);
                table.CheckConstraint("ck_ingestion_proposal_items_kind", "kind IN ('artist_details', 'person', 'title', 'song', 'line_up', 'line_up_member', 'credit', 'evidence')");
                table.CheckConstraint("ck_ingestion_proposal_items_status", "status IN ('pending', 'promoted', 'rejected')");
                table.ForeignKey(
                    name: "FK_ingestion_proposal_items_ingestion_runs_ingestion_run_id",
                    column: x => x.ingestion_run_id,
                    principalTable: "ingestion_runs",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ingestion_run_events",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                ingestion_run_id = table.Column<Guid>(type: "uuid", nullable: false),
                sequence = table.Column<int>(type: "integer", nullable: false),
                message = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ingestion_run_events", x => x.id);
                table.CheckConstraint("ck_ingestion_run_events_sequence", "sequence >= 1");
                table.ForeignKey(
                    name: "FK_ingestion_run_events_ingestion_runs_ingestion_run_id",
                    column: x => x.ingestion_run_id,
                    principalTable: "ingestion_runs",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ux_ingestion_proposal_items_run_client_ref",
            table: "ingestion_proposal_items",
            columns: new[] { "ingestion_run_id", "client_ref" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ux_ingestion_run_events_run_sequence",
            table: "ingestion_run_events",
            columns: new[] { "ingestion_run_id", "sequence" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_ingestion_runs_target_created",
            table: "ingestion_runs",
            columns: new[] { "target_type", "target_id", "created_at_utc" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ingestion_proposal_items");

        migrationBuilder.DropTable(
            name: "ingestion_run_events");

        migrationBuilder.DropTable(
            name: "ingestion_runs");
    }
}
