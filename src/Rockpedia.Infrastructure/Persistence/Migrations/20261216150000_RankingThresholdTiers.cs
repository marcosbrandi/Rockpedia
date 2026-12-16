using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations;

[DbContext(typeof(CatalogDbContext))]
[Migration("20261216150000_RankingThresholdTiers")]
public sealed class RankingThresholdTiers : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ranking_threshold_tiers",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tier_order = table.Column<int>(type: "integer", nullable: false),
                minimum_registered_users = table.Column<int>(type: "integer", nullable: false),
                minimum_global_votes = table.Column<int>(type: "integer", nullable: false),
                minimum_item_votes = table.Column<int>(type: "integer", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_ranking_threshold_tiers", x => x.id);
                table.CheckConstraint("ck_ranking_threshold_tiers_order", "tier_order BETWEEN 1 AND 5");
                table.CheckConstraint("ck_ranking_threshold_tiers_registered_users", "minimum_registered_users >= 0");
                table.CheckConstraint("ck_ranking_threshold_tiers_global_votes", "minimum_global_votes >= 0");
                table.CheckConstraint("ck_ranking_threshold_tiers_item_votes", "minimum_item_votes BETWEEN 1 AND 10");
            });

        migrationBuilder.CreateIndex(
            name: "ux_ranking_threshold_tiers_order",
            table: "ranking_threshold_tiers",
            column: "tier_order",
            unique: true);

        var now = new DateTimeOffset(2026, 12, 16, 0, 0, 0, TimeSpan.Zero);
        var tiers = new[]
        {
            new { Id = Guid.Parse("00000000-0000-7000-8000-000000000001"), Order = 1, Users = 0, Votes = 0, ItemVotes = 1 },
            new { Id = Guid.Parse("00000000-0000-7000-8000-000000000002"), Order = 2, Users = 50, Votes = 100, ItemVotes = 2 },
            new { Id = Guid.Parse("00000000-0000-7000-8000-000000000003"), Order = 3, Users = 200, Votes = 500, ItemVotes = 3 },
            new { Id = Guid.Parse("00000000-0000-7000-8000-000000000004"), Order = 4, Users = 500, Votes = 1500, ItemVotes = 5 },
            new { Id = Guid.Parse("00000000-0000-7000-8000-000000000005"), Order = 5, Users = 1000, Votes = 5000, ItemVotes = 10 }
        };
        foreach (var tier in tiers)
        {
            migrationBuilder.InsertData(
                table: "ranking_threshold_tiers",
                columns: new[] { "id", "tier_order", "minimum_registered_users", "minimum_global_votes", "minimum_item_votes", "created_at_utc", "updated_at_utc" },
                values: new object[] { tier.Id, tier.Order, tier.Users, tier.Votes, tier.ItemVotes, now, now });
        }
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "ranking_threshold_tiers");
}
