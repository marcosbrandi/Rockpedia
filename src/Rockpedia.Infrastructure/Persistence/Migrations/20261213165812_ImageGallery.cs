using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations;

/// <summary>Image gallery: position, caption and primary flag on
/// catalog_images. Existing rows were the single primary image, so
/// they backfill as primary at position 1 (data-preserving).</summary>
public partial class _20261213165812_ImageGallery : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ux_catalog_images_artist_live",
            table: "catalog_images");

        migrationBuilder.DropIndex(
            name: "ux_catalog_images_person_live",
            table: "catalog_images");

        migrationBuilder.DropIndex(
            name: "ux_catalog_images_title_live",
            table: "catalog_images");

        migrationBuilder.AddColumn<string>(
            name: "caption",
            table: "catalog_images",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "is_primary",
            table: "catalog_images",
            type: "boolean",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<int>(
            name: "position",
            table: "catalog_images",
            type: "integer",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.CreateIndex(
            name: "ix_catalog_images_artist_position",
            table: "catalog_images",
            columns: new[] { "artist_id", "position" },
            filter: "NOT is_deleted AND artist_id IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "ix_catalog_images_person_position",
            table: "catalog_images",
            columns: new[] { "person_id", "position" },
            filter: "NOT is_deleted AND person_id IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "ix_catalog_images_title_position",
            table: "catalog_images",
            columns: new[] { "title_id", "position" },
            filter: "NOT is_deleted AND title_id IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "ux_catalog_images_artist_live",
            table: "catalog_images",
            column: "artist_id",
            unique: true,
            filter: "NOT is_deleted AND is_primary AND artist_id IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "ux_catalog_images_person_live",
            table: "catalog_images",
            column: "person_id",
            unique: true,
            filter: "NOT is_deleted AND is_primary AND person_id IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "ux_catalog_images_title_live",
            table: "catalog_images",
            column: "title_id",
            unique: true,
            filter: "NOT is_deleted AND is_primary AND title_id IS NOT NULL");

        migrationBuilder.AddCheckConstraint(
            name: "ck_catalog_images_caption_length",
            table: "catalog_images",
            sql: "caption IS NULL OR char_length(caption) BETWEEN 1 AND 500");

        migrationBuilder.AddCheckConstraint(
            name: "ck_catalog_images_position",
            table: "catalog_images",
            sql: "position > 0");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_catalog_images_artist_position",
            table: "catalog_images");

        migrationBuilder.DropIndex(
            name: "ix_catalog_images_person_position",
            table: "catalog_images");

        migrationBuilder.DropIndex(
            name: "ix_catalog_images_title_position",
            table: "catalog_images");

        migrationBuilder.DropIndex(
            name: "ux_catalog_images_artist_live",
            table: "catalog_images");

        migrationBuilder.DropIndex(
            name: "ux_catalog_images_person_live",
            table: "catalog_images");

        migrationBuilder.DropIndex(
            name: "ux_catalog_images_title_live",
            table: "catalog_images");

        migrationBuilder.DropCheckConstraint(
            name: "ck_catalog_images_caption_length",
            table: "catalog_images");

        migrationBuilder.DropCheckConstraint(
            name: "ck_catalog_images_position",
            table: "catalog_images");

        migrationBuilder.DropColumn(
            name: "caption",
            table: "catalog_images");

        migrationBuilder.DropColumn(
            name: "is_primary",
            table: "catalog_images");

        migrationBuilder.DropColumn(
            name: "position",
            table: "catalog_images");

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
}
