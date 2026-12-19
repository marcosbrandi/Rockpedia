using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Release/Recording slice: Recording with exactly one default
    /// RecordingVersion (P1-B), multi-Title Release, ReleaseFormat
    /// catalog, ordered ReleaseMedia and the ReleaseMedium to Track
    /// tracklist with composite foreign keys (P1-A) and Q11 artist joins.
    /// Pure association rows are hard-deleted; seed rows use fixed
    /// UUIDv7 identifiers like title_types.
    /// </summary>
    public partial class ReleaseRecording : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "recordings",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    song_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    display_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    first_published_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    published_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_recordings", x => x.id);
                    table.CheckConstraint("ck_recordings_status", "status IN ('draft', 'published', 'archived')");
                    table.CheckConstraint("ck_recordings_display_name_length", "display_name IS NULL OR char_length(display_name) <= 200");
                    table.ForeignKey(
                        name: "fk_recordings_songs_song_id",
                        column: x => x.song_id,
                        principalTable: "songs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "recording_artists",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    artist_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    display_position = table.Column<int>(type: "integer", nullable: true),
                    recording_id = table.Column<System.Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_recording_artists", x => x.id);
                    table.CheckConstraint("ck_recording_artists_display_position", "display_position IS NULL OR display_position > 0");
                    table.ForeignKey(
                        name: "fk_recording_artists_recordings_recording_id",
                        column: x => x.recording_id,
                        principalTable: "recordings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_recording_artists_artists_artist_id",
                        column: x => x.artist_id,
                        principalTable: "artists",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "recording_versions",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    is_default = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    kind = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    recording_id = table.Column<System.Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_recording_versions", x => x.id);
                    table.CheckConstraint("ck_recording_versions_kind", "kind IN ('original', 'mix', 'edit', 'remaster', 'other')");
                    table.ForeignKey(
                        name: "fk_recording_versions_recordings_recording_id",
                        column: x => x.recording_id,
                        principalTable: "recordings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "recording_credits",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    credit_detail = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    credited_as = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    display_order = table.Column<int>(type: "integer", nullable: true),
                    normalized_credit_detail = table.Column<string>(type: "text", nullable: false),
                    person_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    recording_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<System.Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_recording_credits", x => x.id);
                    table.CheckConstraint("ck_recording_credits_credited_as_length", "credited_as IS NULL OR char_length(credited_as) <= 200");
                    table.CheckConstraint("ck_recording_credits_credit_detail_length", "credit_detail IS NULL OR char_length(credit_detail) <= 500");
                    table.CheckConstraint("ck_recording_credits_display_order", "display_order IS NULL OR display_order > 0");
                    table.ForeignKey(
                        name: "fk_recording_credits_recordings_recording_id",
                        column: x => x.recording_id,
                        principalTable: "recordings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_recording_credits_persons_person_id",
                        column: x => x.person_id,
                        principalTable: "persons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_recording_credits_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "release_formats",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    code = table.Column<string>(type: "text", nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_release_formats", x => x.id);
                    table.CheckConstraint("ck_release_formats_display_order", "display_order >= 0");
                });

            migrationBuilder.InsertData(
                table: "release_formats",
                columns: new[] { "id", "code", "created_at_utc", "display_order", "is_active", "is_deleted", "name", "updated_at_utc" },
                values: new object[,]
                {
                    { new System.Guid("01950000-0000-7000-8000-000000000001"), "lp", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), 1, true, false, "LP", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01950000-0000-7000-8000-000000000002"), "cd", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), 2, true, false, "CD", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01950000-0000-7000-8000-000000000003"), "cassette", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), 3, true, false, "Cassette", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01950000-0000-7000-8000-000000000004"), "sp", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), 4, true, false, "SP", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01950000-0000-7000-8000-000000000005"), "digital", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), 5, true, false, "Digital", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01950000-0000-7000-8000-000000000006"), "other", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), 6, true, false, "Other", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) }
                });

            migrationBuilder.CreateTable(
                name: "releases",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    edition_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    country_code = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    first_published_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    published_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    release_date = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    release_date_precision = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_releases", x => x.id);
                    table.CheckConstraint("ck_releases_status", "status IN ('draft', 'published', 'archived')");
                    table.CheckConstraint("ck_releases_edition_name_length", "edition_name IS NULL OR char_length(edition_name) <= 200");
                    table.CheckConstraint("ck_releases_country_code", "country_code IS NULL OR country_code ~ '^[A-Z]{2}$'");
                    table.CheckConstraint("ck_releases_release_date", "(release_date IS NULL AND release_date_precision IS NULL) OR (release_date ~ '^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$' AND release_date_precision IN ('exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'))");
                });

            migrationBuilder.CreateTable(
                name: "release_titles",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    display_position = table.Column<int>(type: "integer", nullable: true),
                    release_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    title_id = table.Column<System.Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_release_titles", x => x.id);
                    table.CheckConstraint("ck_release_titles_display_position", "display_position IS NULL OR display_position > 0");
                    table.ForeignKey(
                        name: "fk_release_titles_releases_release_id",
                        column: x => x.release_id,
                        principalTable: "releases",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_release_titles_titles_title_id",
                        column: x => x.title_id,
                        principalTable: "titles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "release_media",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    identifier = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    position = table.Column<int>(type: "integer", nullable: false),
                    release_format_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    release_id = table.Column<System.Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_release_media", x => x.id);
                    table.CheckConstraint("ck_release_media_position", "position > 0");
                    table.CheckConstraint("ck_release_media_identifier_length", "identifier IS NULL OR char_length(identifier) <= 100");
                    table.ForeignKey(
                        name: "fk_release_media_releases_release_id",
                        column: x => x.release_id,
                        principalTable: "releases",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_release_media_release_formats_release_format_id",
                        column: x => x.release_format_id,
                        principalTable: "release_formats",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tracks",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false),
                    recording_version_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    release_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    release_medium_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    title_id = table.Column<System.Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tracks", x => x.id);
                    table.CheckConstraint("ck_tracks_position", "position > 0");
                    table.ForeignKey(
                        name: "fk_tracks_recording_versions_recording_version_id",
                        column: x => x.recording_version_id,
                        principalTable: "recording_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "track_artists",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    artist_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    display_position = table.Column<int>(type: "integer", nullable: true),
                    track_id = table.Column<System.Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_track_artists", x => x.id);
                    table.CheckConstraint("ck_track_artists_display_position", "display_position IS NULL OR display_position > 0");
                    table.ForeignKey(
                        name: "fk_track_artists_tracks_track_id",
                        column: x => x.track_id,
                        principalTable: "tracks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_track_artists_artists_artist_id",
                        column: x => x.artist_id,
                        principalTable: "artists",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_recordings_song_id",
                table: "recordings",
                column: "song_id");

            migrationBuilder.CreateIndex(
                name: "ux_recording_artists_recording_artist",
                table: "recording_artists",
                columns: new[] { "recording_id", "artist_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_recording_artists_artist_id",
                table: "recording_artists",
                column: "artist_id");

            migrationBuilder.CreateIndex(
                name: "ux_recording_versions_default",
                table: "recording_versions",
                column: "recording_id",
                unique: true,
                filter: "is_default AND NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ix_recording_versions_recording_id",
                table: "recording_versions",
                column: "recording_id");

            migrationBuilder.CreateIndex(
                name: "ux_recording_credits_target_person_role_detail",
                table: "recording_credits",
                columns: new[] { "recording_id", "person_id", "role_id", "normalized_credit_detail" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ix_recording_credits_person_id",
                table: "recording_credits",
                column: "person_id");

            migrationBuilder.CreateIndex(
                name: "ix_recording_credits_role_id",
                table: "recording_credits",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "ux_release_formats_code",
                table: "release_formats",
                column: "code",
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "AK_release_titles_release_id_title_id",
                table: "release_titles",
                columns: new[] { "release_id", "title_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_release_titles_release_title",
                table: "release_titles",
                columns: new[] { "release_id", "title_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_release_titles_title_id",
                table: "release_titles",
                column: "title_id");

            migrationBuilder.CreateIndex(
                name: "AK_release_media_id_release_id",
                table: "release_media",
                columns: new[] { "id", "release_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_release_media_release_position",
                table: "release_media",
                columns: new[] { "release_id", "position" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ux_release_media_id_release",
                table: "release_media",
                columns: new[] { "id", "release_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_release_media_release_format_id",
                table: "release_media",
                column: "release_format_id");

            migrationBuilder.CreateIndex(
                name: "ux_tracks_medium_position",
                table: "tracks",
                columns: new[] { "release_medium_id", "position" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ix_tracks_medium_release",
                table: "tracks",
                columns: new[] { "release_medium_id", "release_id" });

            migrationBuilder.CreateIndex(
                name: "ix_tracks_release_title",
                table: "tracks",
                columns: new[] { "release_id", "title_id" });

            migrationBuilder.CreateIndex(
                name: "ix_tracks_recording_version_id",
                table: "tracks",
                column: "recording_version_id");

            // PostgreSQL requires referenced unique indexes to exist before
            // a foreign key is added. The composite unique indexes above are
            // created after all tables, so add these cross-table constraints
            // only after their target indexes are in place.
            migrationBuilder.AddForeignKey(
                name: "fk_tracks_release_media_release_medium_id_release_id",
                table: "tracks",
                columns: new[] { "release_medium_id", "release_id" },
                principalTable: "release_media",
                principalColumns: new[] { "id", "release_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_tracks_release_titles_release_id_title_id",
                table: "tracks",
                columns: new[] { "release_id", "title_id" },
                principalTable: "release_titles",
                principalColumns: new[] { "release_id", "title_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.CreateIndex(
                name: "ux_track_artists_track_artist",
                table: "track_artists",
                columns: new[] { "track_id", "artist_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_track_artists_artist_id",
                table: "track_artists",
                column: "artist_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "track_artists");

            migrationBuilder.DropTable(
                name: "tracks");

            migrationBuilder.DropTable(
                name: "release_media");

            migrationBuilder.DropTable(
                name: "release_titles");

            migrationBuilder.DropTable(
                name: "releases");

            migrationBuilder.DropTable(
                name: "release_formats");

            migrationBuilder.DropTable(
                name: "recording_credits");

            migrationBuilder.DropTable(
                name: "recording_versions");

            migrationBuilder.DropTable(
                name: "recording_artists");

            migrationBuilder.DropTable(
                name: "recordings");
        }
    }
}
