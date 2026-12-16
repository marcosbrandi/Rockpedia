using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations;

[DbContext(typeof(CatalogDbContext))]
[Migration("20261216120000_SongRatingsAndFivePointScale")]
public sealed class SongRatingsAndFivePointScale : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Convert legacy 0-10 half-point scores to the approved whole 1-5
        // scale. PostgreSQL ROUND(numeric) rounds .5 away from zero.
        migrationBuilder.Sql("""
            ALTER TABLE title_ratings
                DROP CONSTRAINT ck_title_ratings_score;
            UPDATE title_ratings
                SET score = LEAST(5, GREATEST(1, ROUND(score / 2.0)));
            ALTER TABLE title_ratings
                ALTER COLUMN score TYPE numeric(1,0)
                USING score::numeric(1,0);
            ALTER TABLE title_ratings
                ADD CONSTRAINT ck_title_ratings_score
                CHECK (score >= 1 AND score <= 5 AND score = floor(score));
            """);

        migrationBuilder.CreateTable(
            name: "song_ratings",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                song_id = table.Column<Guid>(type: "uuid", nullable: false),
                score = table.Column<decimal>(type: "numeric(1,0)", precision: 1, scale: 0, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_song_ratings", x => x.id);
                table.CheckConstraint("ck_song_ratings_score", "score >= 1 AND score <= 5 AND score = floor(score)");
                table.ForeignKey(
                    name: "fk_song_ratings_users_user_id",
                    column: x => x.user_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_song_ratings_songs_song_id",
                    column: x => x.song_id,
                    principalTable: "songs",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ux_song_ratings_user_song",
            table: "song_ratings",
            columns: new[] { "user_id", "song_id" },
            unique: true,
            filter: "NOT is_deleted");
        migrationBuilder.CreateIndex(
            name: "ix_song_ratings_song_id",
            table: "song_ratings",
            column: "song_id");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "song_ratings");
        // Reversing the lossy scale conversion cannot restore original
        // half-point values; retain the normalized whole score on rollback.
        migrationBuilder.Sql("""
            ALTER TABLE title_ratings DROP CONSTRAINT ck_title_ratings_score;
            ALTER TABLE title_ratings
                ALTER COLUMN score TYPE numeric(3,1)
                USING score::numeric(3,1);
            ALTER TABLE title_ratings
                ADD CONSTRAINT ck_title_ratings_score
                CHECK (score >= 0 AND score <= 10 AND score * 2 = floor(score * 2));
            """);
    }
}
