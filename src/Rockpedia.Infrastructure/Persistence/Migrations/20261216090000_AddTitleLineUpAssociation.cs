using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations;

/// <summary>Optional Title-to-Line-up association with database-enforced same-Artist ownership (PC-05).</summary>
public partial class AddTitleLineUpAssociation : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<System.Guid>(
            name: "line_up_id", table: "titles", type: "uuid", nullable: true);

        migrationBuilder.AddUniqueConstraint(
            name: "ak_line_ups_id_artist_id", table: "line_ups",
            columns: new[] { "id", "artist_id" });

        migrationBuilder.CreateIndex(
            name: "ix_titles_line_up_id_artist_id", table: "titles",
            columns: new[] { "line_up_id", "artist_id" });

        migrationBuilder.AddForeignKey(
            name: "fk_titles_line_ups_line_up_id_artist_id",
            table: "titles", columns: new[] { "line_up_id", "artist_id" },
            principalTable: "line_ups", principalColumns: new[] { "id", "artist_id" },
            onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_titles_line_ups_line_up_id_artist_id", table: "titles");
        migrationBuilder.DropIndex(name: "ix_titles_line_up_id_artist_id", table: "titles");
        migrationBuilder.DropUniqueConstraint(name: "ak_line_ups_id_artist_id", table: "line_ups");
        migrationBuilder.DropColumn(name: "line_up_id", table: "titles");
    }
}
