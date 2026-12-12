using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCatalogCore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "audit");

            migrationBuilder.CreateTable(
                name: "title_types",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    is_collection_eligible = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    is_rating_eligible = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_title_types", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "artists",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    first_published_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    published_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_artists", x => x.id);
                    table.CheckConstraint("ck_artists_status", "status IN ('draft', 'published', 'archived')");
                });

            migrationBuilder.CreateTable(
                name: "line_ups",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    artist_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    differentiator = table.Column<string>(maxLength: 32, type: "character varying(32)", nullable: true),
                    start_date = table.Column<string>(maxLength: 10, type: "character varying(10)", nullable: true),
                    start_date_precision = table.Column<string>(type: "text", nullable: true),
                    end_date = table.Column<string>(maxLength: 10, type: "character varying(10)", nullable: true),
                    end_date_precision = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    first_published_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    published_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_line_ups", x => x.id);
                    table.CheckConstraint("ck_line_ups_status", "status IN ('draft', 'published', 'archived')");
                    table.CheckConstraint("ck_line_ups_differentiator_length", "differentiator IS NULL OR char_length(differentiator) <= 32");
                    table.CheckConstraint("ck_line_ups_start_date", "(start_date IS NULL AND start_date_precision IS NULL) OR (start_date ~ '^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$' AND start_date_precision IN ('exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'))");
                    table.CheckConstraint("ck_line_ups_end_date", "(end_date IS NULL AND end_date_precision IS NULL) OR (end_date ~ '^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$' AND end_date_precision IN ('exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'))");
                    table.ForeignKey(
                        name: "fk_line_ups_artists_artist_id",
                        column: x => x.artist_id,
                        principalTable: "artists",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "songs",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    artist_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    first_published_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    published_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_songs", x => x.id);
                    table.CheckConstraint("ck_songs_status", "status IN ('draft', 'published', 'archived')");
                    table.ForeignKey(
                        name: "fk_songs_artists_artist_id",
                        column: x => x.artist_id,
                        principalTable: "artists",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "titles",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    artist_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    title_type_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    first_published_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    published_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_titles", x => x.id);
                    table.CheckConstraint("ck_titles_status", "status IN ('draft', 'published', 'archived')");
                    table.ForeignKey(
                        name: "fk_titles_artists_artist_id",
                        column: x => x.artist_id,
                        principalTable: "artists",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_titles_title_types_title_type_id",
                        column: x => x.title_type_id,
                        principalTable: "title_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "title_songs",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    title_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    song_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    default_position = table.Column<int>(type: "integer", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_title_songs", x => x.id);
                    table.CheckConstraint("ck_title_songs_default_position", "default_position > 0");
                    table.ForeignKey(
                        name: "fk_title_songs_songs_song_id",
                        column: x => x.song_id,
                        principalTable: "songs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_title_songs_titles_title_id",
                        column: x => x.title_id,
                        principalTable: "titles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "audit_events",
                schema: "audit",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    sequence = table.Column<long>(type: "bigint", nullable: false),
                    occurred_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    actor_type = table.Column<string>(type: "text", nullable: false),
                    actor_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    correlation_id = table.Column<System.Guid>(type: "uuid", nullable: true),
                    entity_type = table.Column<string>(type: "text", nullable: false),
                    entity_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    operation = table.Column<string>(type: "text", nullable: false),
                    before_json = table.Column<string>(type: "jsonb", nullable: true),
                    after_json = table.Column<string>(type: "jsonb", nullable: true),
                    outcome = table.Column<string>(type: "text", nullable: false),
                    failure_reason = table.Column<string>(type: "text", nullable: true),
                    hash_algorithm_version = table.Column<string>(type: "text", nullable: false),
                    previous_hash = table.Column<string>(maxLength: 64, type: "character varying(64)", nullable: false),
                    row_hash = table.Column<string>(maxLength: 64, type: "character varying(64)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_events", x => x.id);
                    table.CheckConstraint("ck_audit_events_sequence", "sequence > 0");
                    table.CheckConstraint("ck_audit_events_actor_type", "actor_type IN ('human_user', 'admin', 'agent', 'integration', 'automated_process')");
                    table.CheckConstraint("ck_audit_events_outcome", "outcome IN ('succeeded', 'failed', 'rolled_back')");
                    table.CheckConstraint("ck_audit_events_hashes", "char_length(previous_hash) = 64 AND char_length(row_hash) = 64");
                    table.CheckConstraint("ck_audit_events_failure_reason", "outcome = 'succeeded' OR failure_reason IS NOT NULL");
                });

            migrationBuilder.InsertData(
                table: "title_types",
                columns: new[] { "id", "code", "created_at_utc", "is_active", "is_collection_eligible", "is_deleted", "is_rating_eligible", "name", "updated_at_utc" },
                values: new object[,]
                {
                    { new System.Guid("01900000-0000-7000-8000-000000000001"), "album", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), true, true, false, true, "Album", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01900000-0000-7000-8000-000000000002"), "ep", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), true, true, false, true, "EP", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01900000-0000-7000-8000-000000000003"), "single", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), true, true, false, true, "Single", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01900000-0000-7000-8000-000000000004"), "compilation", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), true, true, false, true, "Compilation", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01900000-0000-7000-8000-000000000005"), "live_album", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), true, true, false, true, "Live Album", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01900000-0000-7000-8000-000000000006"), "soundtrack", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), true, true, false, true, "Soundtrack", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01900000-0000-7000-8000-000000000007"), "demo", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), true, true, false, true, "Demo", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01900000-0000-7000-8000-000000000008"), "box_set", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), true, true, false, true, "Box Set", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { new System.Guid("01900000-0000-7000-8000-000000000009"), "other", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), true, false, false, false, "Other", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) }
                });

            migrationBuilder.CreateIndex(
                name: "ux_title_types_code",
                table: "title_types",
                column: "code",
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ix_line_ups_artist_id",
                table: "line_ups",
                column: "artist_id");

            migrationBuilder.CreateIndex(
                name: "ux_line_ups_artist_name_differentiator",
                table: "line_ups",
                columns: new[] { "artist_id", "name", "differentiator" },
                unique: true,
                filter: "differentiator IS NOT NULL AND NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ix_songs_artist_id",
                table: "songs",
                column: "artist_id");

            migrationBuilder.CreateIndex(
                name: "ix_titles_artist_id",
                table: "titles",
                column: "artist_id");

            migrationBuilder.CreateIndex(
                name: "ix_titles_title_type_id",
                table: "titles",
                column: "title_type_id");

            migrationBuilder.CreateIndex(
                name: "ix_title_songs_song_id",
                table: "title_songs",
                column: "song_id");

            migrationBuilder.CreateIndex(
                name: "ux_title_songs_title_song",
                table: "title_songs",
                columns: new[] { "title_id", "song_id" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ux_title_songs_title_default_position",
                table: "title_songs",
                columns: new[] { "title_id", "default_position" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ux_audit_events_sequence",
                table: "audit_events",
                schema: "audit",
                column: "sequence",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_audit_events_entity_history",
                table: "audit_events",
                schema: "audit",
                columns: new[] { "entity_type", "entity_id", "occurred_at_utc" },
                descending: new[] { false, false, true });

            migrationBuilder.CreateIndex(
                name: "ix_audit_events_actor",
                table: "audit_events",
                schema: "audit",
                columns: new[] { "actor_id", "occurred_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_events_correlation",
                table: "audit_events",
                schema: "audit",
                column: "correlation_id");

            migrationBuilder.CreateIndex(
                name: "ix_audit_events_time_sequence_brin",
                table: "audit_events",
                schema: "audit",
                columns: new[] { "occurred_at_utc", "sequence" })
                .Annotation("Npgsql:IndexMethod", "brin");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "title_songs");

            migrationBuilder.DropTable(
                name: "line_ups");

            migrationBuilder.DropTable(
                name: "titles");

            migrationBuilder.DropTable(
                name: "songs");

            migrationBuilder.DropTable(
                name: "audit_events",
                schema: "audit");

            migrationBuilder.DropTable(
                name: "artists");

            migrationBuilder.DropTable(
                name: "title_types");
        }
    }
}
