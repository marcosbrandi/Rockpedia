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

        migrationBuilder.Sql("""
            INSERT INTO ranking_threshold_tiers
                (id, tier_order, minimum_registered_users, minimum_global_votes,
                 minimum_item_votes, created_at_utc, updated_at_utc)
            VALUES
                ('00000000-0000-7000-8000-000000000001', 1, 0, 0, 1, '2026-12-16T00:00:00Z', '2026-12-16T00:00:00Z'),
                ('00000000-0000-7000-8000-000000000002', 2, 50, 100, 2, '2026-12-16T00:00:00Z', '2026-12-16T00:00:00Z'),
                ('00000000-0000-7000-8000-000000000003', 3, 200, 500, 3, '2026-12-16T00:00:00Z', '2026-12-16T00:00:00Z'),
                ('00000000-0000-7000-8000-000000000004', 4, 500, 1500, 5, '2026-12-16T00:00:00Z', '2026-12-16T00:00:00Z'),
                ('00000000-0000-7000-8000-000000000005', 5, 1000, 5000, 10, '2026-12-16T00:00:00Z', '2026-12-16T00:00:00Z');
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "ranking_threshold_tiers");
}
