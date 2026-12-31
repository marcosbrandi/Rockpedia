using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Persistence.Migrations;

[DbContext(typeof(CatalogDbContext))]
[Migration("20261231120000_ArtistType")]
public sealed class ArtistType : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Database is empty; default 'band' only satisfies NOT NULL, no inference.
        migrationBuilder.AddColumn<string>(
            name: "type", table: "artists", type: "character varying(32)",
            maxLength: 32, nullable: false, defaultValue: "band");
        migrationBuilder.AddCheckConstraint(
            "ck_artists_type", "artists", "type IN ('band','solo_artist','project')");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint("ck_artists_type", "artists");
        migrationBuilder.DropColumn(name: "type", table: "artists");
    }
}
