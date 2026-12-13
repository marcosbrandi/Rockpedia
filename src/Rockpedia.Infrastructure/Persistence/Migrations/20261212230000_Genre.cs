using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Genre slice (step 3.3): administered genre catalog with depth-two
    /// taxonomy and typed aliases, plus independent Title/Song tagging.
    /// Seed rows use fixed UUIDv7 identifiers like title_types.
    /// </summary>
    public partial class Genre : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "genres",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    canonical_name = table.Column<string>(type: "text", nullable: false),
                    normalized_canonical_name = table.Column<string>(type: "text", nullable: false),
                    slug = table.Column<string>(type: "text", nullable: false),
                    parent_genre_id = table.Column<System.Guid>(type: "uuid", nullable: true),
                    description = table.Column<string>(type: "text", nullable: true),
                    display_order = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_genres", x => x.id);
                    table.CheckConstraint("ck_genres_display_order", "display_order >= 0");
                    table.ForeignKey(
                        name: "fk_genres_genres_parent_genre_id",
                        column: x => x.parent_genre_id,
                        principalTable: "genres",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "genre_aliases",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    genre_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    alias = table.Column<string>(type: "text", nullable: false),
                    normalized_alias = table.Column<string>(type: "text", nullable: false),
                    alias_type = table.Column<string>(type: "text", nullable: false),
                    note = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_genre_aliases", x => x.id);
                    table.CheckConstraint("ck_genre_aliases_alias_type", "alias_type IN ('synonym', 'abbreviation', 'expanded_form', 'former_name', 'other')");
                    table.ForeignKey(
                        name: "fk_genre_aliases_genres_genre_id",
                        column: x => x.genre_id,
                        principalTable: "genres",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "title_genres",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    title_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    genre_id = table.Column<System.Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_title_genres", x => x.id);
                    table.ForeignKey(
                        name: "fk_title_genres_titles_title_id",
                        column: x => x.title_id,
                        principalTable: "titles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_title_genres_genres_genre_id",
                        column: x => x.genre_id,
                        principalTable: "genres",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "song_genres",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    song_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    genre_id = table.Column<System.Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_song_genres", x => x.id);
                    table.ForeignKey(
                        name: "fk_song_genres_songs_song_id",
                        column: x => x.song_id,
                        principalTable: "songs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_song_genres_genres_genre_id",
                        column: x => x.genre_id,
                        principalTable: "genres",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "genres",
                columns: new[] { "id", "canonical_name", "created_at_utc", "description", "display_order", "is_active", "is_deleted", "normalized_canonical_name", "parent_genre_id", "slug", "updated_at_utc" },
                values: new object[,]
                {
                    { new System.Guid("01940000-0000-7000-8000-000000000001"), "Classic Rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 1, true, false, "classic rock", null, "classic-rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000002"), "Hard Rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 2, true, false, "hard rock", null, "hard-rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000003"), "Heavy Metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 3, true, false, "heavy metal", null, "heavy-metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000004"), "Progressive Rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 4, true, false, "progressive rock", null, "progressive-rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000005"), "Blues Rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 5, true, false, "blues rock", null, "blues-rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000006"), "Folk Rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 6, true, false, "folk rock", null, "folk-rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000007"), "Psychedelic Rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 7, true, false, "psychedelic rock", null, "psychedelic-rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000008"), "Southern Rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 8, true, false, "southern rock", null, "southern-rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000009"), "Glam Rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 9, true, false, "glam rock", null, "glam-rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000010"), "Punk Rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 10, true, false, "punk rock", null, "punk-rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000011"), "Alternative Rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 11, true, false, "alternative rock", null, "alternative-rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000012"), "Arena Rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 12, true, false, "arena rock", null, "arena-rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000013"), "NWOBHM", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 13, true, false, "nwobhm", new System.Guid("01940000-0000-7000-8000-000000000003"), "nwobhm", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000014"), "Thrash Metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 14, true, false, "thrash metal", new System.Guid("01940000-0000-7000-8000-000000000003"), "thrash-metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000015"), "Speed Metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 15, true, false, "speed metal", new System.Guid("01940000-0000-7000-8000-000000000003"), "speed-metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000016"), "Death Metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 16, true, false, "death metal", new System.Guid("01940000-0000-7000-8000-000000000003"), "death-metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000017"), "Black Metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 17, true, false, "black metal", new System.Guid("01940000-0000-7000-8000-000000000003"), "black-metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000018"), "Doom Metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 18, true, false, "doom metal", new System.Guid("01940000-0000-7000-8000-000000000003"), "doom-metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000019"), "Power Metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 19, true, false, "power metal", new System.Guid("01940000-0000-7000-8000-000000000003"), "power-metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000020"), "Progressive Metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 20, true, false, "progressive metal", new System.Guid("01940000-0000-7000-8000-000000000003"), "progressive-metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000021"), "Symphonic Metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 21, true, false, "symphonic metal", new System.Guid("01940000-0000-7000-8000-000000000003"), "symphonic-metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000022"), "Folk Metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 22, true, false, "folk metal", new System.Guid("01940000-0000-7000-8000-000000000003"), "folk-metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000023"), "Groove Metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 23, true, false, "groove metal", new System.Guid("01940000-0000-7000-8000-000000000003"), "groove-metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000024"), "Metalcore", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 24, true, false, "metalcore", new System.Guid("01940000-0000-7000-8000-000000000003"), "metalcore", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000025"), "Nu Metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 25, true, false, "nu metal", new System.Guid("01940000-0000-7000-8000-000000000003"), "nu-metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000026"), "Glam Metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 26, true, false, "glam metal", new System.Guid("01940000-0000-7000-8000-000000000003"), "glam-metal", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000027"), "Symphonic Prog", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 27, true, false, "symphonic prog", new System.Guid("01940000-0000-7000-8000-000000000004"), "symphonic-prog", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000028"), "Krautrock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 28, true, false, "krautrock", new System.Guid("01940000-0000-7000-8000-000000000004"), "krautrock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000029"), "Canterbury Scene", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 29, true, false, "canterbury scene", new System.Guid("01940000-0000-7000-8000-000000000004"), "canterbury-scene", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000030"), "Zeuhl", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 30, true, false, "zeuhl", new System.Guid("01940000-0000-7000-8000-000000000004"), "zeuhl", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000031"), "Grunge", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 31, true, false, "grunge", new System.Guid("01940000-0000-7000-8000-000000000011"), "grunge", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000032"), "Britpop", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 32, true, false, "britpop", new System.Guid("01940000-0000-7000-8000-000000000011"), "britpop", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000033"), "Indie Rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 33, true, false, "indie rock", new System.Guid("01940000-0000-7000-8000-000000000011"), "indie-rock", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000034"), "Hardcore Punk", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 34, true, false, "hardcore punk", new System.Guid("01940000-0000-7000-8000-000000000010"), "hardcore-punk", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000035"), "Post-Punk", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 35, true, false, "post-punk", new System.Guid("01940000-0000-7000-8000-000000000010"), "post-punk", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01940000-0000-7000-8000-000000000036"), "New Wave", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 36, true, false, "new wave", new System.Guid("01940000-0000-7000-8000-000000000010"), "new-wave", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) }
                });

            migrationBuilder.CreateIndex(
                name: "ux_genres_normalized_canonical_name",
                table: "genres",
                column: "normalized_canonical_name",
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ux_genres_slug",
                table: "genres",
                column: "slug",
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "IX_genres_parent_genre_id",
                table: "genres",
                column: "parent_genre_id");

            migrationBuilder.CreateIndex(
                name: "ux_genre_aliases_genre_normalized_alias",
                table: "genre_aliases",
                columns: new[] { "genre_id", "normalized_alias" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ix_genre_aliases_normalized_alias",
                table: "genre_aliases",
                column: "normalized_alias");

            migrationBuilder.CreateIndex(
                name: "ux_title_genres_title_genre",
                table: "title_genres",
                columns: new[] { "title_id", "genre_id" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "IX_title_genres_genre_id",
                table: "title_genres",
                column: "genre_id");

            migrationBuilder.CreateIndex(
                name: "ux_song_genres_song_genre",
                table: "song_genres",
                columns: new[] { "song_id", "genre_id" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "IX_song_genres_genre_id",
                table: "song_genres",
                column: "genre_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "song_genres");

            migrationBuilder.DropTable(
                name: "title_genres");

            migrationBuilder.DropTable(
                name: "genre_aliases");

            migrationBuilder.DropTable(
                name: "genres");
        }
    }
}
