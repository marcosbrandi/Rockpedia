using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Descriptive-fields step (owner-approved set, 2026-12-12), all
    /// optional: Artist origin country/city, formed/ended partial dates
    /// and biography; Person birth/death partial dates and places and
    /// biography; Title original release date and description; Song
    /// description; Release record label, catalog number and barcode;
    /// Recording date and location; Genre description capped at 5,000
    /// characters. Partial dates follow the Q6 stored form with check
    /// constraints. Images/covers and external links stay out.
    /// </summary>
    public partial class DescriptiveFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "origin_country_code",
                table: "artists",
                type: "character varying(2)",
                maxLength: 2,
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "origin_city",
                table: "artists",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "formed_date",
                table: "artists",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "formed_date_precision",
                table: "artists",
                type: "text",
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "ended_date",
                table: "artists",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "ended_date_precision",
                table: "artists",
                type: "text",
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "biography",
                table: "artists",
                type: "character varying(5000)",
                maxLength: 5000,
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "birth_date",
                table: "persons",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "birth_date_precision",
                table: "persons",
                type: "text",
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "birth_place",
                table: "persons",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "death_date",
                table: "persons",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "death_date_precision",
                table: "persons",
                type: "text",
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "death_place",
                table: "persons",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "biography",
                table: "persons",
                type: "character varying(5000)",
                maxLength: 5000,
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "original_release_date",
                table: "titles",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "original_release_date_precision",
                table: "titles",
                type: "text",
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "description",
                table: "titles",
                type: "character varying(5000)",
                maxLength: 5000,
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "description",
                table: "songs",
                type: "character varying(5000)",
                maxLength: 5000,
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "recording_date",
                table: "recordings",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "recording_date_precision",
                table: "recordings",
                type: "text",
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "recording_location",
                table: "recordings",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "record_label",
                table: "releases",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "catalog_number",
                table: "releases",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "barcode",
                table: "releases",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);
            migrationBuilder.AddCheckConstraint(
                name: "ck_artists_origin_country_code",
                table: "artists",
                sql: "origin_country_code IS NULL OR origin_country_code ~ '^[A-Z]{2}$'");
            migrationBuilder.AddCheckConstraint(
                name: "ck_artists_formed_date",
                table: "artists",
                sql: "(formed_date IS NULL AND formed_date_precision IS NULL) OR (formed_date ~ '^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$' AND formed_date_precision IN ('exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'))");
            migrationBuilder.AddCheckConstraint(
                name: "ck_artists_ended_date",
                table: "artists",
                sql: "(ended_date IS NULL AND ended_date_precision IS NULL) OR (ended_date ~ '^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$' AND ended_date_precision IN ('exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'))");
            migrationBuilder.AddCheckConstraint(
                name: "ck_persons_birth_date",
                table: "persons",
                sql: "(birth_date IS NULL AND birth_date_precision IS NULL) OR (birth_date ~ '^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$' AND birth_date_precision IN ('exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'))");
            migrationBuilder.AddCheckConstraint(
                name: "ck_persons_death_date",
                table: "persons",
                sql: "(death_date IS NULL AND death_date_precision IS NULL) OR (death_date ~ '^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$' AND death_date_precision IN ('exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'))");
            migrationBuilder.AddCheckConstraint(
                name: "ck_titles_original_release_date",
                table: "titles",
                sql: "(original_release_date IS NULL AND original_release_date_precision IS NULL) OR (original_release_date ~ '^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$' AND original_release_date_precision IN ('exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'))");
            migrationBuilder.AddCheckConstraint(
                name: "ck_recordings_recording_date",
                table: "recordings",
                sql: "(recording_date IS NULL AND recording_date_precision IS NULL) OR (recording_date ~ '^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$' AND recording_date_precision IN ('exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'))");
            migrationBuilder.AlterColumn<string>(
                name: "description",
                table: "genres",
                type: "character varying(5000)",
                maxLength: 5000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_recordings_recording_date",
                table: "recordings");
            migrationBuilder.DropCheckConstraint(
                name: "ck_titles_original_release_date",
                table: "titles");
            migrationBuilder.DropCheckConstraint(
                name: "ck_persons_death_date",
                table: "persons");
            migrationBuilder.DropCheckConstraint(
                name: "ck_persons_birth_date",
                table: "persons");
            migrationBuilder.DropCheckConstraint(
                name: "ck_artists_ended_date",
                table: "artists");
            migrationBuilder.DropCheckConstraint(
                name: "ck_artists_formed_date",
                table: "artists");
            migrationBuilder.DropCheckConstraint(
                name: "ck_artists_origin_country_code",
                table: "artists");
            migrationBuilder.DropColumn(
                name: "origin_country_code",
                table: "artists");
            migrationBuilder.DropColumn(
                name: "origin_city",
                table: "artists");
            migrationBuilder.DropColumn(
                name: "formed_date",
                table: "artists");
            migrationBuilder.DropColumn(
                name: "formed_date_precision",
                table: "artists");
            migrationBuilder.DropColumn(
                name: "ended_date",
                table: "artists");
            migrationBuilder.DropColumn(
                name: "ended_date_precision",
                table: "artists");
            migrationBuilder.DropColumn(
                name: "biography",
                table: "artists");
            migrationBuilder.DropColumn(
                name: "birth_date",
                table: "persons");
            migrationBuilder.DropColumn(
                name: "birth_date_precision",
                table: "persons");
            migrationBuilder.DropColumn(
                name: "birth_place",
                table: "persons");
            migrationBuilder.DropColumn(
                name: "death_date",
                table: "persons");
            migrationBuilder.DropColumn(
                name: "death_date_precision",
                table: "persons");
            migrationBuilder.DropColumn(
                name: "death_place",
                table: "persons");
            migrationBuilder.DropColumn(
                name: "biography",
                table: "persons");
            migrationBuilder.DropColumn(
                name: "original_release_date",
                table: "titles");
            migrationBuilder.DropColumn(
                name: "original_release_date_precision",
                table: "titles");
            migrationBuilder.DropColumn(
                name: "description",
                table: "titles");
            migrationBuilder.DropColumn(
                name: "description",
                table: "songs");
            migrationBuilder.DropColumn(
                name: "recording_date",
                table: "recordings");
            migrationBuilder.DropColumn(
                name: "recording_date_precision",
                table: "recordings");
            migrationBuilder.DropColumn(
                name: "recording_location",
                table: "recordings");
            migrationBuilder.DropColumn(
                name: "record_label",
                table: "releases");
            migrationBuilder.DropColumn(
                name: "catalog_number",
                table: "releases");
            migrationBuilder.DropColumn(
                name: "barcode",
                table: "releases");
            migrationBuilder.AlterColumn<string>(
                name: "description",
                table: "genres",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(5000)",
                oldMaxLength: 5000,
                oldNullable: true);
        }
    }
}
