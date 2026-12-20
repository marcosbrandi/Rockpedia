using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations;

public partial class _20261220120000_CatalogReferences : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "catalog_references",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                source_id = table.Column<Guid>(type: "uuid", nullable: false),
                artist_id = table.Column<Guid>(type: "uuid", nullable: true),
                person_id = table.Column<Guid>(type: "uuid", nullable: true),
                title_id = table.Column<Guid>(type: "uuid", nullable: true),
                song_id = table.Column<Guid>(type: "uuid", nullable: true),
                note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                locator = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_catalog_references", x => x.id);
                table.CheckConstraint("ck_catalog_references_exactly_one_target",
                    "(CASE WHEN artist_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN person_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN title_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN song_id IS NOT NULL THEN 1 ELSE 0 END) = 1");
                table.CheckConstraint("ck_catalog_references_note_length",
                    "note IS NULL OR char_length(note) BETWEEN 1 AND 1000");
                table.CheckConstraint("ck_catalog_references_locator_length",
                    "locator IS NULL OR char_length(locator) BETWEEN 1 AND 200");
                table.ForeignKey("FK_catalog_references_artists_artist_id", x => x.artist_id, "artists", "id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_catalog_references_persons_person_id", x => x.person_id, "persons", "id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_catalog_references_songs_song_id", x => x.song_id, "songs", "id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_catalog_references_sources_source_id", x => x.source_id, "sources", "id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_catalog_references_titles_title_id", x => x.title_id, "titles", "id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_catalog_references_artist_id", "catalog_references", "artist_id");
        migrationBuilder.CreateIndex("IX_catalog_references_person_id", "catalog_references", "person_id");
        migrationBuilder.CreateIndex("IX_catalog_references_song_id", "catalog_references", "song_id");
        migrationBuilder.CreateIndex("ix_catalog_references_source_id", "catalog_references", "source_id");
        migrationBuilder.CreateIndex("IX_catalog_references_title_id", "catalog_references", "title_id");
        migrationBuilder.CreateIndex("ux_catalog_references_source_artist", "catalog_references",
            new[] { "source_id", "artist_id" }, unique: true,
            filter: "is_deleted = false AND artist_id IS NOT NULL");
        migrationBuilder.CreateIndex("ux_catalog_references_source_person", "catalog_references",
            new[] { "source_id", "person_id" }, unique: true,
            filter: "is_deleted = false AND person_id IS NOT NULL");
        migrationBuilder.CreateIndex("ux_catalog_references_source_title", "catalog_references",
            new[] { "source_id", "title_id" }, unique: true,
            filter: "is_deleted = false AND title_id IS NOT NULL");
        migrationBuilder.CreateIndex("ux_catalog_references_source_song", "catalog_references",
            new[] { "source_id", "song_id" }, unique: true,
            filter: "is_deleted = false AND song_id IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "catalog_references");
    }
}
