using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261213113634_CatalogImages : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "catalog_images",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                title_id = table.Column<Guid>(type: "uuid", nullable: true),
                artist_id = table.Column<Guid>(type: "uuid", nullable: true),
                person_id = table.Column<Guid>(type: "uuid", nullable: true),
                storage_key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                content_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                size_bytes = table.Column<long>(type: "bigint", nullable: false),
                width = table.Column<int>(type: "integer", nullable: true),
                height = table.Column<int>(type: "integer", nullable: true),
                credit_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                uploaded_by = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                uploaded_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_catalog_images", x => x.id);
                table.CheckConstraint("ck_catalog_images_content_type", "content_type IN ('image/jpeg', 'image/png', 'image/webp')");
                table.CheckConstraint("ck_catalog_images_credit_note_length", "credit_note IS NULL OR char_length(credit_note) BETWEEN 1 AND 500");
                table.CheckConstraint("ck_catalog_images_dimensions", "(width IS NULL OR width > 0) AND (height IS NULL OR height > 0)");
                table.CheckConstraint("ck_catalog_images_exactly_one_owner", "(CASE WHEN title_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN artist_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN person_id IS NOT NULL THEN 1 ELSE 0 END) = 1");
                table.CheckConstraint("ck_catalog_images_size_bytes", "size_bytes BETWEEN 1 AND 10485760");
                table.ForeignKey(
                    name: "FK_catalog_images_artists_artist_id",
                    column: x => x.artist_id,
                    principalTable: "artists",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_catalog_images_persons_person_id",
                    column: x => x.person_id,
                    principalTable: "persons",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_catalog_images_titles_title_id",
                    column: x => x.title_id,
                    principalTable: "titles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_catalog_images_storage_key",
            table: "catalog_images",
            column: "storage_key");

        migrationBuilder.CreateIndex(
            name: "ux_catalog_images_artist_live",
            table: "catalog_images",
            column: "artist_id",
            unique: true,
            filter: "NOT is_deleted AND artist_id IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "ux_catalog_images_person_live",
            table: "catalog_images",
            column: "person_id",
            unique: true,
            filter: "NOT is_deleted AND person_id IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "ux_catalog_images_title_live",
            table: "catalog_images",
            column: "title_id",
            unique: true,
            filter: "NOT is_deleted AND title_id IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "catalog_images");
    }
}
