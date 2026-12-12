using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Person/credits slice (step 3.1, P1-D, Q7): persons, roles with
    /// contexts and aliases, line-up members, title/song credits, activity
    /// types/periods, default roles and typed Person/Artist aliases.
    /// Seed rows use fixed UUIDv7 identifiers like title_types.
    /// </summary>
    public partial class PersonCredits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "persons",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    first_published_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    published_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    birth_name = table.Column<string>(maxLength: 200, type: "character varying(200)", nullable: false),
                    artist_id = table.Column<System.Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_persons", x => x.id);
                    table.CheckConstraint("ck_persons_status", "status IN ('draft', 'published', 'archived')");
                    table.CheckConstraint("ck_persons_birth_name_length", "char_length(birth_name) BETWEEN 1 AND 200");
                    table.ForeignKey(
                        name: "fk_persons_artists_artist_id",
                        column: x => x.artist_id,
                        principalTable: "artists",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    canonical_name = table.Column<string>(type: "text", nullable: false),
                    normalized_canonical_name = table.Column<string>(type: "text", nullable: false),
                    slug = table.Column<string>(type: "text", nullable: false),
                    category = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    display_order = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_roles", x => x.id);
                    table.CheckConstraint("ck_roles_category", "category IN ('performance', 'composition', 'production', 'technical', 'other')");
                    table.CheckConstraint("ck_roles_display_order", "display_order >= 0");
                });

            migrationBuilder.CreateTable(
                name: "role_contexts",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    role_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    context = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_role_contexts", x => x.id);
                    table.CheckConstraint("ck_role_contexts_context", "context IN ('line_up_member', 'title_credit', 'song_credit', 'recording_credit')");
                    table.ForeignKey(
                        name: "fk_role_contexts_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "role_aliases",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    role_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    alias = table.Column<string>(type: "text", nullable: false),
                    normalized_alias = table.Column<string>(type: "text", nullable: false),
                    note = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_role_aliases", x => x.id);
                    table.ForeignKey(
                        name: "fk_role_aliases_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "line_up_members",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    line_up_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    start_date = table.Column<string>(maxLength: 10, type: "character varying(10)", nullable: true),
                    start_date_precision = table.Column<string>(type: "text", nullable: true),
                    end_date = table.Column<string>(maxLength: 10, type: "character varying(10)", nullable: true),
                    end_date_precision = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_line_up_members", x => x.id);
                    table.CheckConstraint("ck_line_up_members_start_date", "(start_date IS NULL AND start_date_precision IS NULL) OR (start_date ~ '^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$' AND start_date_precision IN ('exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'))");
                    table.CheckConstraint("ck_line_up_members_end_date", "(end_date IS NULL AND end_date_precision IS NULL) OR (end_date ~ '^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$' AND end_date_precision IN ('exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'))");
                    table.ForeignKey(
                        name: "fk_line_up_members_line_ups_line_up_id",
                        column: x => x.line_up_id,
                        principalTable: "line_ups",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_line_up_members_persons_person_id",
                        column: x => x.person_id,
                        principalTable: "persons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "line_up_member_roles",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    line_up_member_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<System.Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_line_up_member_roles", x => x.id);
                    table.ForeignKey(
                        name: "fk_line_up_member_roles_line_up_members_line_up_member_id",
                        column: x => x.line_up_member_id,
                        principalTable: "line_up_members",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_line_up_member_roles_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "title_credits",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    title_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    credited_as = table.Column<string>(maxLength: 200, type: "character varying(200)", nullable: true),
                    credit_detail = table.Column<string>(maxLength: 500, type: "character varying(500)", nullable: true),
                    normalized_credit_detail = table.Column<string>(type: "text", nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_title_credits", x => x.id);
                    table.CheckConstraint("ck_title_credits_credited_as_length", "credited_as IS NULL OR char_length(credited_as) <= 200");
                    table.CheckConstraint("ck_title_credits_credit_detail_length", "credit_detail IS NULL OR char_length(credit_detail) <= 500");
                    table.CheckConstraint("ck_title_credits_display_order", "display_order IS NULL OR display_order > 0");
                    table.ForeignKey(
                        name: "fk_title_credits_persons_person_id",
                        column: x => x.person_id,
                        principalTable: "persons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_title_credits_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_title_credits_titles_title_id",
                        column: x => x.title_id,
                        principalTable: "titles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "song_credits",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    song_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    credited_as = table.Column<string>(maxLength: 200, type: "character varying(200)", nullable: true),
                    credit_detail = table.Column<string>(maxLength: 500, type: "character varying(500)", nullable: true),
                    normalized_credit_detail = table.Column<string>(type: "text", nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_song_credits", x => x.id);
                    table.CheckConstraint("ck_song_credits_credited_as_length", "credited_as IS NULL OR char_length(credited_as) <= 200");
                    table.CheckConstraint("ck_song_credits_credit_detail_length", "credit_detail IS NULL OR char_length(credit_detail) <= 500");
                    table.CheckConstraint("ck_song_credits_display_order", "display_order IS NULL OR display_order > 0");
                    table.ForeignKey(
                        name: "fk_song_credits_persons_person_id",
                        column: x => x.person_id,
                        principalTable: "persons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_song_credits_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_song_credits_songs_song_id",
                        column: x => x.song_id,
                        principalTable: "songs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "person_activity_types",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_person_activity_types", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "person_activity_periods",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    person_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    activity_type_id = table.Column<System.Guid>(type: "uuid", nullable: true),
                    is_ongoing = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    note = table.Column<string>(type: "text", nullable: true),
                    start_date = table.Column<string>(maxLength: 10, type: "character varying(10)", nullable: true),
                    start_date_precision = table.Column<string>(type: "text", nullable: true),
                    end_date = table.Column<string>(maxLength: 10, type: "character varying(10)", nullable: true),
                    end_date_precision = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_person_activity_periods", x => x.id);
                    table.CheckConstraint("ck_person_activity_periods_ongoing", "NOT is_ongoing OR end_date IS NULL");
                    table.CheckConstraint("ck_person_activity_periods_start_date", "(start_date IS NULL AND start_date_precision IS NULL) OR (start_date ~ '^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$' AND start_date_precision IN ('exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'))");
                    table.CheckConstraint("ck_person_activity_periods_end_date", "(end_date IS NULL AND end_date_precision IS NULL) OR (end_date ~ '^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$' AND end_date_precision IN ('exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'))");
                    table.ForeignKey(
                        name: "fk_person_activity_periods_persons_person_id",
                        column: x => x.person_id,
                        principalTable: "persons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_person_activity_periods_person_activity_types_activity_type_id",
                        column: x => x.activity_type_id,
                        principalTable: "person_activity_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "person_default_roles",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    person_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_person_default_roles", x => x.id);
                    table.CheckConstraint("ck_person_default_roles_display_order", "display_order IS NULL OR display_order > 0");
                    table.ForeignKey(
                        name: "fk_person_default_roles_persons_person_id",
                        column: x => x.person_id,
                        principalTable: "persons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_person_default_roles_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "person_aliases",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    person_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    alias = table.Column<string>(maxLength: 200, type: "character varying(200)", nullable: false),
                    normalized_alias = table.Column<string>(type: "text", nullable: false),
                    alias_type = table.Column<string>(type: "text", nullable: false),
                    note = table.Column<string>(type: "text", nullable: true),
                    display_order = table.Column<int>(type: "integer", nullable: true),
                    valid_from = table.Column<string>(maxLength: 10, type: "character varying(10)", nullable: true),
                    valid_from_precision = table.Column<string>(type: "text", nullable: true),
                    valid_to = table.Column<string>(maxLength: 10, type: "character varying(10)", nullable: true),
                    valid_to_precision = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_person_aliases", x => x.id);
                    table.CheckConstraint("ck_person_aliases_alias_length", "char_length(alias) BETWEEN 1 AND 200");
                    table.CheckConstraint("ck_person_aliases_display_order", "display_order IS NULL OR display_order > 0");
                    table.CheckConstraint("ck_person_aliases_valid_from", "(valid_from IS NULL AND valid_from_precision IS NULL) OR (valid_from ~ '^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$' AND valid_from_precision IN ('exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'))");
                    table.CheckConstraint("ck_person_aliases_valid_to", "(valid_to IS NULL AND valid_to_precision IS NULL) OR (valid_to ~ '^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$' AND valid_to_precision IN ('exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'))");
                    table.CheckConstraint("ck_person_aliases_alias_type", "alias_type IN ('stage_name', 'pseudonym', 'former_name', 'spelling_variant', 'other')");
                    table.ForeignKey(
                        name: "fk_person_aliases_persons_person_id",
                        column: x => x.person_id,
                        principalTable: "persons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artist_aliases",
                columns: table => new
                {
                    id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<System.DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    artist_id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    alias = table.Column<string>(maxLength: 200, type: "character varying(200)", nullable: false),
                    normalized_alias = table.Column<string>(type: "text", nullable: false),
                    alias_type = table.Column<string>(type: "text", nullable: false),
                    note = table.Column<string>(type: "text", nullable: true),
                    display_order = table.Column<int>(type: "integer", nullable: true),
                    valid_from = table.Column<string>(maxLength: 10, type: "character varying(10)", nullable: true),
                    valid_from_precision = table.Column<string>(type: "text", nullable: true),
                    valid_to = table.Column<string>(maxLength: 10, type: "character varying(10)", nullable: true),
                    valid_to_precision = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_artist_aliases", x => x.id);
                    table.CheckConstraint("ck_artist_aliases_alias_length", "char_length(alias) BETWEEN 1 AND 200");
                    table.CheckConstraint("ck_artist_aliases_display_order", "display_order IS NULL OR display_order > 0");
                    table.CheckConstraint("ck_artist_aliases_valid_from", "(valid_from IS NULL AND valid_from_precision IS NULL) OR (valid_from ~ '^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$' AND valid_from_precision IN ('exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'))");
                    table.CheckConstraint("ck_artist_aliases_valid_to", "(valid_to IS NULL AND valid_to_precision IS NULL) OR (valid_to ~ '^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$' AND valid_to_precision IN ('exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'))");
                    table.CheckConstraint("ck_artist_aliases_alias_type", "alias_type IN ('former_name', 'abbreviation', 'spelling_variant', 'alternate_billing', 'other')");
                    table.ForeignKey(
                        name: "fk_artist_aliases_artists_artist_id",
                        column: x => x.artist_id,
                        principalTable: "artists",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "canonical_name", "category", "created_at_utc", "description", "display_order", "id", "is_active", "is_deleted", "normalized_canonical_name", "slug", "updated_at_utc" },
                values: new object[,]
                {
                    { "lead vocals", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 1, new System.Guid("01910000-0000-7000-8000-000000000001"), true, false, "lead vocals", "lead-vocals", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "vocals", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 2, new System.Guid("01910000-0000-7000-8000-000000000002"), true, false, "vocals", "vocals", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "backing vocals", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 3, new System.Guid("01910000-0000-7000-8000-000000000003"), true, false, "backing vocals", "backing-vocals", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "lead guitar", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 4, new System.Guid("01910000-0000-7000-8000-000000000004"), true, false, "lead guitar", "lead-guitar", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "rhythm guitar", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 5, new System.Guid("01910000-0000-7000-8000-000000000005"), true, false, "rhythm guitar", "rhythm-guitar", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "acoustic guitar", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 6, new System.Guid("01910000-0000-7000-8000-000000000006"), true, false, "acoustic guitar", "acoustic-guitar", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "bass guitar", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 7, new System.Guid("01910000-0000-7000-8000-000000000007"), true, false, "bass guitar", "bass-guitar", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "drums", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 8, new System.Guid("01910000-0000-7000-8000-000000000008"), true, false, "drums", "drums", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "percussion", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 9, new System.Guid("01910000-0000-7000-8000-000000000009"), true, false, "percussion", "percussion", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "keyboards", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 10, new System.Guid("01910000-0000-7000-8000-000000000010"), true, false, "keyboards", "keyboards", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "piano", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 11, new System.Guid("01910000-0000-7000-8000-000000000011"), true, false, "piano", "piano", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "organ", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 12, new System.Guid("01910000-0000-7000-8000-000000000012"), true, false, "organ", "organ", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "synthesizer", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 13, new System.Guid("01910000-0000-7000-8000-000000000013"), true, false, "synthesizer", "synthesizer", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "harmonica", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 14, new System.Guid("01910000-0000-7000-8000-000000000014"), true, false, "harmonica", "harmonica", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "violin", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 15, new System.Guid("01910000-0000-7000-8000-000000000015"), true, false, "violin", "violin", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "cello", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 16, new System.Guid("01910000-0000-7000-8000-000000000016"), true, false, "cello", "cello", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "flute", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 17, new System.Guid("01910000-0000-7000-8000-000000000017"), true, false, "flute", "flute", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "saxophone", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 18, new System.Guid("01910000-0000-7000-8000-000000000018"), true, false, "saxophone", "saxophone", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "trumpet", "performance", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 19, new System.Guid("01910000-0000-7000-8000-000000000019"), true, false, "trumpet", "trumpet", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "composer", "composition", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 20, new System.Guid("01910000-0000-7000-8000-000000000020"), true, false, "composer", "composer", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "lyricist", "composition", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 21, new System.Guid("01910000-0000-7000-8000-000000000021"), true, false, "lyricist", "lyricist", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "arranger", "composition", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 22, new System.Guid("01910000-0000-7000-8000-000000000022"), true, false, "arranger", "arranger", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "orchestrator", "composition", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 23, new System.Guid("01910000-0000-7000-8000-000000000023"), true, false, "orchestrator", "orchestrator", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "producer", "production", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 24, new System.Guid("01910000-0000-7000-8000-000000000024"), true, false, "producer", "producer", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "co-producer", "production", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 25, new System.Guid("01910000-0000-7000-8000-000000000025"), true, false, "co-producer", "co-producer", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "executive producer", "production", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 26, new System.Guid("01910000-0000-7000-8000-000000000026"), true, false, "executive producer", "executive-producer", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording engineer", "technical", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 27, new System.Guid("01910000-0000-7000-8000-000000000027"), true, false, "recording engineer", "recording-engineer", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "mixing engineer", "technical", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 28, new System.Guid("01910000-0000-7000-8000-000000000028"), true, false, "mixing engineer", "mixing-engineer", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "mastering engineer", "technical", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 29, new System.Guid("01910000-0000-7000-8000-000000000029"), true, false, "mastering engineer", "mastering-engineer", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "editor", "technical", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), null, 30, new System.Guid("01910000-0000-7000-8000-000000000030"), true, false, "editor", "editor", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                });

            migrationBuilder.InsertData(
                table: "role_contexts",
                columns: new[] { "context", "created_at_utc", "id", "is_deleted", "role_id", "updated_at_utc" },
                values: new object[,]
                {
                    { "line_up_member", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000001"), false, new System.Guid("01910000-0000-7000-8000-000000000001"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000002"), false, new System.Guid("01910000-0000-7000-8000-000000000001"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000003"), false, new System.Guid("01910000-0000-7000-8000-000000000001"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000004"), false, new System.Guid("01910000-0000-7000-8000-000000000001"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "line_up_member", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000005"), false, new System.Guid("01910000-0000-7000-8000-000000000002"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000006"), false, new System.Guid("01910000-0000-7000-8000-000000000002"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000007"), false, new System.Guid("01910000-0000-7000-8000-000000000002"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000008"), false, new System.Guid("01910000-0000-7000-8000-000000000002"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000009"), false, new System.Guid("01910000-0000-7000-8000-000000000003"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000010"), false, new System.Guid("01910000-0000-7000-8000-000000000003"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000011"), false, new System.Guid("01910000-0000-7000-8000-000000000003"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "line_up_member", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000012"), false, new System.Guid("01910000-0000-7000-8000-000000000004"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000013"), false, new System.Guid("01910000-0000-7000-8000-000000000004"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000014"), false, new System.Guid("01910000-0000-7000-8000-000000000004"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000015"), false, new System.Guid("01910000-0000-7000-8000-000000000004"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "line_up_member", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000016"), false, new System.Guid("01910000-0000-7000-8000-000000000005"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000017"), false, new System.Guid("01910000-0000-7000-8000-000000000005"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000018"), false, new System.Guid("01910000-0000-7000-8000-000000000005"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000019"), false, new System.Guid("01910000-0000-7000-8000-000000000005"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "line_up_member", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000020"), false, new System.Guid("01910000-0000-7000-8000-000000000006"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000021"), false, new System.Guid("01910000-0000-7000-8000-000000000006"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000022"), false, new System.Guid("01910000-0000-7000-8000-000000000006"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000023"), false, new System.Guid("01910000-0000-7000-8000-000000000006"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "line_up_member", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000024"), false, new System.Guid("01910000-0000-7000-8000-000000000007"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000025"), false, new System.Guid("01910000-0000-7000-8000-000000000007"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000026"), false, new System.Guid("01910000-0000-7000-8000-000000000007"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000027"), false, new System.Guid("01910000-0000-7000-8000-000000000007"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "line_up_member", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000028"), false, new System.Guid("01910000-0000-7000-8000-000000000008"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000029"), false, new System.Guid("01910000-0000-7000-8000-000000000008"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000030"), false, new System.Guid("01910000-0000-7000-8000-000000000008"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000031"), false, new System.Guid("01910000-0000-7000-8000-000000000008"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "line_up_member", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000032"), false, new System.Guid("01910000-0000-7000-8000-000000000009"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000033"), false, new System.Guid("01910000-0000-7000-8000-000000000009"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000034"), false, new System.Guid("01910000-0000-7000-8000-000000000009"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000035"), false, new System.Guid("01910000-0000-7000-8000-000000000009"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "line_up_member", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000036"), false, new System.Guid("01910000-0000-7000-8000-000000000010"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000037"), false, new System.Guid("01910000-0000-7000-8000-000000000010"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000038"), false, new System.Guid("01910000-0000-7000-8000-000000000010"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000039"), false, new System.Guid("01910000-0000-7000-8000-000000000010"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "line_up_member", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000040"), false, new System.Guid("01910000-0000-7000-8000-000000000011"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000041"), false, new System.Guid("01910000-0000-7000-8000-000000000011"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000042"), false, new System.Guid("01910000-0000-7000-8000-000000000011"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000043"), false, new System.Guid("01910000-0000-7000-8000-000000000011"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "line_up_member", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000044"), false, new System.Guid("01910000-0000-7000-8000-000000000012"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000045"), false, new System.Guid("01910000-0000-7000-8000-000000000012"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000046"), false, new System.Guid("01910000-0000-7000-8000-000000000012"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000047"), false, new System.Guid("01910000-0000-7000-8000-000000000012"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "line_up_member", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000048"), false, new System.Guid("01910000-0000-7000-8000-000000000013"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000049"), false, new System.Guid("01910000-0000-7000-8000-000000000013"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000050"), false, new System.Guid("01910000-0000-7000-8000-000000000013"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000051"), false, new System.Guid("01910000-0000-7000-8000-000000000013"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "line_up_member", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000052"), false, new System.Guid("01910000-0000-7000-8000-000000000014"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000053"), false, new System.Guid("01910000-0000-7000-8000-000000000014"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000054"), false, new System.Guid("01910000-0000-7000-8000-000000000014"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000055"), false, new System.Guid("01910000-0000-7000-8000-000000000014"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "line_up_member", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000056"), false, new System.Guid("01910000-0000-7000-8000-000000000015"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000057"), false, new System.Guid("01910000-0000-7000-8000-000000000015"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000058"), false, new System.Guid("01910000-0000-7000-8000-000000000015"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000059"), false, new System.Guid("01910000-0000-7000-8000-000000000015"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "line_up_member", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000060"), false, new System.Guid("01910000-0000-7000-8000-000000000016"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000061"), false, new System.Guid("01910000-0000-7000-8000-000000000016"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000062"), false, new System.Guid("01910000-0000-7000-8000-000000000016"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000063"), false, new System.Guid("01910000-0000-7000-8000-000000000016"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "line_up_member", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000064"), false, new System.Guid("01910000-0000-7000-8000-000000000017"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000065"), false, new System.Guid("01910000-0000-7000-8000-000000000017"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000066"), false, new System.Guid("01910000-0000-7000-8000-000000000017"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000067"), false, new System.Guid("01910000-0000-7000-8000-000000000017"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "line_up_member", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000068"), false, new System.Guid("01910000-0000-7000-8000-000000000018"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000069"), false, new System.Guid("01910000-0000-7000-8000-000000000018"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000070"), false, new System.Guid("01910000-0000-7000-8000-000000000018"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000071"), false, new System.Guid("01910000-0000-7000-8000-000000000018"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "line_up_member", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000072"), false, new System.Guid("01910000-0000-7000-8000-000000000019"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000073"), false, new System.Guid("01910000-0000-7000-8000-000000000019"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000074"), false, new System.Guid("01910000-0000-7000-8000-000000000019"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000075"), false, new System.Guid("01910000-0000-7000-8000-000000000019"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000076"), false, new System.Guid("01910000-0000-7000-8000-000000000020"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000077"), false, new System.Guid("01910000-0000-7000-8000-000000000021"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000078"), false, new System.Guid("01910000-0000-7000-8000-000000000022"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000079"), false, new System.Guid("01910000-0000-7000-8000-000000000022"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000080"), false, new System.Guid("01910000-0000-7000-8000-000000000023"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "song_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000081"), false, new System.Guid("01910000-0000-7000-8000-000000000023"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000082"), false, new System.Guid("01910000-0000-7000-8000-000000000024"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000083"), false, new System.Guid("01910000-0000-7000-8000-000000000024"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000084"), false, new System.Guid("01910000-0000-7000-8000-000000000025"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000085"), false, new System.Guid("01910000-0000-7000-8000-000000000025"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000086"), false, new System.Guid("01910000-0000-7000-8000-000000000026"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000087"), false, new System.Guid("01910000-0000-7000-8000-000000000026"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000088"), false, new System.Guid("01910000-0000-7000-8000-000000000027"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000089"), false, new System.Guid("01910000-0000-7000-8000-000000000027"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000090"), false, new System.Guid("01910000-0000-7000-8000-000000000028"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000091"), false, new System.Guid("01910000-0000-7000-8000-000000000028"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000092"), false, new System.Guid("01910000-0000-7000-8000-000000000029"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000093"), false, new System.Guid("01910000-0000-7000-8000-000000000029"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "title_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000094"), false, new System.Guid("01910000-0000-7000-8000-000000000030"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording_credit", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01920000-0000-7000-8000-000000000095"), false, new System.Guid("01910000-0000-7000-8000-000000000030"), new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                });

            migrationBuilder.InsertData(
                table: "person_activity_types",
                columns: new[] { "code", "created_at_utc", "id", "is_active", "is_deleted", "name", "updated_at_utc" },
                values: new object[,]
                {
                    { "performing", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01930000-0000-7000-8000-000000000001"), true, false, "Performing", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "songwriting", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01930000-0000-7000-8000-000000000002"), true, false, "Songwriting", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "recording", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01930000-0000-7000-8000-000000000003"), true, false, "Recording", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "production", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01930000-0000-7000-8000-000000000004"), true, false, "Production", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                    { "other", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero), new System.Guid("01930000-0000-7000-8000-000000000005"), true, false, "Other", new System.DateTimeOffset(2026, 12, 12, 0, 0, 0, 0, System.TimeSpan.Zero) },
                });

            migrationBuilder.CreateIndex(
                name: "ux_persons_artist_id",
                table: "persons",
                column: "artist_id",
                unique: true,
                filter: "artist_id IS NOT NULL AND NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ux_roles_normalized_canonical_name",
                table: "roles",
                column: "normalized_canonical_name",
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ux_roles_slug",
                table: "roles",
                column: "slug",
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ux_role_contexts_role_context",
                table: "role_contexts",
                columns: new[] { "role_id", "context" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ux_role_aliases_role_normalized_alias",
                table: "role_aliases",
                columns: new[] { "role_id", "normalized_alias" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ix_role_aliases_normalized_alias",
                table: "role_aliases",
                column: "normalized_alias");

            migrationBuilder.CreateIndex(
                name: "ux_line_up_members_line_up_person",
                table: "line_up_members",
                columns: new[] { "line_up_id", "person_id" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ix_line_up_members_person_id",
                table: "line_up_members",
                column: "person_id");

            migrationBuilder.CreateIndex(
                name: "ux_line_up_member_roles_member_role",
                table: "line_up_member_roles",
                columns: new[] { "line_up_member_id", "role_id" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ix_title_credits_person_id",
                table: "title_credits",
                column: "person_id");

            migrationBuilder.CreateIndex(
                name: "ux_title_credits_target_person_role_detail",
                table: "title_credits",
                columns: new[] { "title_id", "person_id", "role_id", "normalized_credit_detail" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ix_song_credits_person_id",
                table: "song_credits",
                column: "person_id");

            migrationBuilder.CreateIndex(
                name: "ux_song_credits_target_person_role_detail",
                table: "song_credits",
                columns: new[] { "song_id", "person_id", "role_id", "normalized_credit_detail" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ux_person_activity_types_code",
                table: "person_activity_types",
                column: "code",
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ix_person_activity_periods_person_id",
                table: "person_activity_periods",
                column: "person_id");

            migrationBuilder.CreateIndex(
                name: "ux_person_default_roles_person_role",
                table: "person_default_roles",
                columns: new[] { "person_id", "role_id" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ix_person_aliases_normalized_alias",
                table: "person_aliases",
                column: "normalized_alias");

            migrationBuilder.CreateIndex(
                name: "ux_person_aliases_person_normalized_alias",
                table: "person_aliases",
                columns: new[] { "person_id", "normalized_alias" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ix_artist_aliases_normalized_alias",
                table: "artist_aliases",
                column: "normalized_alias");

            migrationBuilder.CreateIndex(
                name: "ux_artist_aliases_artist_normalized_alias",
                table: "artist_aliases",
                columns: new[] { "artist_id", "normalized_alias" },
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "IX_line_up_member_roles_role_id",
                table: "line_up_member_roles",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_title_credits_role_id",
                table: "title_credits",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_song_credits_role_id",
                table: "song_credits",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_person_activity_periods_activity_type_id",
                table: "person_activity_periods",
                column: "activity_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_person_default_roles_role_id",
                table: "person_default_roles",
                column: "role_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artist_aliases");

            migrationBuilder.DropTable(
                name: "person_aliases");

            migrationBuilder.DropTable(
                name: "person_default_roles");

            migrationBuilder.DropTable(
                name: "person_activity_periods");

            migrationBuilder.DropTable(
                name: "person_activity_types");

            migrationBuilder.DropTable(
                name: "song_credits");

            migrationBuilder.DropTable(
                name: "title_credits");

            migrationBuilder.DropTable(
                name: "line_up_member_roles");

            migrationBuilder.DropTable(
                name: "line_up_members");

            migrationBuilder.DropTable(
                name: "role_aliases");

            migrationBuilder.DropTable(
                name: "role_contexts");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropTable(
                name: "persons");
        }
    }
}
