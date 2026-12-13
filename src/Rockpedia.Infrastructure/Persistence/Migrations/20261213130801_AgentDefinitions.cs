using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261213130801_AgentDefinitions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "agent_definitions",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                target = table.Column<string>(type: "text", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                current_version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_agent_definitions", x => x.id);
                table.CheckConstraint("ck_agent_definitions_current_version", "current_version >= 1");
                table.CheckConstraint("ck_agent_definitions_key_length", "char_length(key) BETWEEN 1 AND 100");
                table.CheckConstraint("ck_agent_definitions_name_length", "char_length(name) BETWEEN 1 AND 200");
                table.CheckConstraint("ck_agent_definitions_target", "target IN ('artist', 'person', 'title', 'song')");
            });

        migrationBuilder.CreateTable(
            name: "agent_definition_versions",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                agent_definition_id = table.Column<Guid>(type: "uuid", nullable: false),
                version_number = table.Column<int>(type: "integer", nullable: false),
                markdown_content = table.Column<string>(type: "character varying(100000)", maxLength: 100000, nullable: false),
                content_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                created_by = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                change_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_agent_definition_versions", x => x.id);
                table.CheckConstraint("ck_agent_definition_versions_content_hash_length", "char_length(content_hash) = 64");
                table.CheckConstraint("ck_agent_definition_versions_markdown_length", "char_length(markdown_content) BETWEEN 1 AND 100000");
                table.CheckConstraint("ck_agent_definition_versions_version_number", "version_number >= 1");
                table.ForeignKey(
                    name: "FK_agent_definition_versions_agent_definitions_agent_definitio~",
                    column: x => x.agent_definition_id,
                    principalTable: "agent_definitions",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ux_agent_definition_versions_definition_version",
            table: "agent_definition_versions",
            columns: new[] { "agent_definition_id", "version_number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ux_agent_definitions_key",
            table: "agent_definitions",
            column: "key",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "agent_definition_versions");

        migrationBuilder.DropTable(
            name: "agent_definitions");
    }
}
