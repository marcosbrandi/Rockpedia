using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Rating/collection/comments slice: minimal local users (iss + sub
    /// keyed, nullable until Auth-Gateway login), Title ratings (0-10
    /// half points), private collection items (owned/wishlist) and
    /// comments on Title/Artist/Song with exactly one target foreign key
    /// and a moderation state. Soft-delete with partial unique indexes,
    /// RESTRICT foreign keys (P1-A).
    /// </summary>
    public partial class RatingCollectionComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    issuer = table.Column<string>(type: "text", nullable: true),
                    subject = table.Column<string>(type: "text", nullable: true),
                    display_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                    table.CheckConstraint("ck_users_issuer_subject_pair", "(issuer IS NULL) = (subject IS NULL)");
                });

            migrationBuilder.CreateTable(
                name: "title_ratings",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    user_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    title_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    score = table.Column<decimal>(type: "numeric(3,1)", precision: 3, scale: 1, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_title_ratings", x => x.id);
                    table.CheckConstraint("ck_title_ratings_score", "score >= 0 AND score <= 10 AND score * 2 = floor(score * 2)");
                    table.ForeignKey(
                        name: "fk_title_ratings_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_title_ratings_titles_title_id",
                        column: x => x.title_id,
                        principalTable: "titles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "collection_items",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    user_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    title_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    personal_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    added_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_collection_items", x => x.id);
                    table.CheckConstraint("ck_collection_items_status", "status IN ('owned', 'wishlist')");
                    table.ForeignKey(
                        name: "fk_collection_items_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_collection_items_titles_title_id",
                        column: x => x.title_id,
                        principalTable: "titles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "comments",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    author_user_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    title_id = table.Column<System.Guid>(type: "uuid", nullable: true),
                    artist_id = table.Column<System.Guid>(type: "uuid", nullable: true),
                    song_id = table.Column<System.Guid>(type: "uuid", nullable: true),
                    body = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    moderation_state = table.Column<string>(type: "text", nullable: false),
                    edited_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_comments", x => x.id);
                    table.CheckConstraint("ck_comments_exactly_one_target", "(CASE WHEN title_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN artist_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN song_id IS NOT NULL THEN 1 ELSE 0 END) = 1");
                    table.CheckConstraint("ck_comments_moderation_state", "moderation_state IN ('visible', 'hidden')");
                    table.CheckConstraint("ck_comments_body_length", "char_length(body) BETWEEN 1 AND 4000");
                    table.ForeignKey(
                        name: "fk_comments_users_author_user_id",
                        column: x => x.author_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_comments_titles_title_id",
                        column: x => x.title_id,
                        principalTable: "titles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_comments_artists_artist_id",
                        column: x => x.artist_id,
                        principalTable: "artists",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_comments_songs_song_id",
                        column: x => x.song_id,
                        principalTable: "songs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ux_users_issuer_subject",
                table: "users",
                columns: new[] { "issuer", "subject" },
                unique: true,
                filter: "NOT is_deleted AND issuer IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_title_ratings_title_id",
                table: "title_ratings",
                column: "title_id");

            migrationBuilder.CreateIndex(
                name: "ux_title_ratings_user_title",
                table: "title_ratings",
                columns: new[] { "user_id", "title_id" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ix_collection_items_title_id",
                table: "collection_items",
                column: "title_id");

            migrationBuilder.CreateIndex(
                name: "ux_collection_items_user_title",
                table: "collection_items",
                columns: new[] { "user_id", "title_id" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ix_comments_artist_id",
                table: "comments",
                column: "artist_id");

            migrationBuilder.CreateIndex(
                name: "ix_comments_author_user_id",
                table: "comments",
                column: "author_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_comments_song_id",
                table: "comments",
                column: "song_id");

            migrationBuilder.CreateIndex(
                name: "ix_comments_title_id",
                table: "comments",
                column: "title_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "collection_items");

            migrationBuilder.DropTable(
                name: "comments");

            migrationBuilder.DropTable(
                name: "title_ratings");

            migrationBuilder.DropTable(
                name: "users");
        }
    }
}
