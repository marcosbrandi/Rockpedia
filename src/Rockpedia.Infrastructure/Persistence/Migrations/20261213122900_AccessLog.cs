using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261213122900_AccessLog : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "access_logs",
            schema: "audit",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                occurred_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                method = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                path_template = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                status_code = table.Column<int>(type: "integer", nullable: false),
                duration_milliseconds = table.Column<long>(type: "bigint", nullable: false),
                actor_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                actor_id = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                resolved_ip = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                forwarded_for_raw = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                user_agent = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                referer = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                correlation_id = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_access_logs", x => x.id);
                table.CheckConstraint("ck_access_logs_duration", "duration_milliseconds >= 0");
                table.CheckConstraint("ck_access_logs_status_code", "status_code BETWEEN 100 AND 599");
            });

        migrationBuilder.CreateIndex(
            name: "ix_access_logs_occurred_at",
            schema: "audit",
            table: "access_logs",
            column: "occurred_at_utc");

        migrationBuilder.CreateIndex(
            name: "ix_access_logs_path_time",
            schema: "audit",
            table: "access_logs",
            columns: new[] { "path_template", "occurred_at_utc" });

        migrationBuilder.CreateIndex(
            name: "ix_access_logs_status_time",
            schema: "audit",
            table: "access_logs",
            columns: new[] { "status_code", "occurred_at_utc" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "access_logs",
            schema: "audit");
    }
}
