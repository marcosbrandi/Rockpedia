using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261213115314_RecordMerge : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "merged_into_id",
            table: "titles",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "merged_into_id",
            table: "songs",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "merged_into_id",
            table: "persons",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "merged_into_id",
            table: "artists",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "ix_titles_merged_into_id",
            table: "titles",
            column: "merged_into_id");

        migrationBuilder.AddCheckConstraint(
            name: "ck_titles_merged_into_not_self",
            table: "titles",
            sql: "merged_into_id IS NULL OR merged_into_id <> id");

        migrationBuilder.CreateIndex(
            name: "ix_songs_merged_into_id",
            table: "songs",
            column: "merged_into_id");

        migrationBuilder.AddCheckConstraint(
            name: "ck_songs_merged_into_not_self",
            table: "songs",
            sql: "merged_into_id IS NULL OR merged_into_id <> id");

        migrationBuilder.CreateIndex(
            name: "ix_persons_merged_into_id",
            table: "persons",
            column: "merged_into_id");

        migrationBuilder.AddCheckConstraint(
            name: "ck_persons_merged_into_not_self",
            table: "persons",
            sql: "merged_into_id IS NULL OR merged_into_id <> id");

        migrationBuilder.CreateIndex(
            name: "ix_artists_merged_into_id",
            table: "artists",
            column: "merged_into_id");

        migrationBuilder.AddCheckConstraint(
            name: "ck_artists_merged_into_not_self",
            table: "artists",
            sql: "merged_into_id IS NULL OR merged_into_id <> id");

        migrationBuilder.AddForeignKey(
            name: "FK_artists_artists_merged_into_id",
            table: "artists",
            column: "merged_into_id",
            principalTable: "artists",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_persons_persons_merged_into_id",
            table: "persons",
            column: "merged_into_id",
            principalTable: "persons",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_songs_songs_merged_into_id",
            table: "songs",
            column: "merged_into_id",
            principalTable: "songs",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_titles_titles_merged_into_id",
            table: "titles",
            column: "merged_into_id",
            principalTable: "titles",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_artists_artists_merged_into_id",
            table: "artists");

        migrationBuilder.DropForeignKey(
            name: "FK_persons_persons_merged_into_id",
            table: "persons");

        migrationBuilder.DropForeignKey(
            name: "FK_songs_songs_merged_into_id",
            table: "songs");

        migrationBuilder.DropForeignKey(
            name: "FK_titles_titles_merged_into_id",
            table: "titles");

        migrationBuilder.DropIndex(
            name: "ix_titles_merged_into_id",
            table: "titles");

        migrationBuilder.DropCheckConstraint(
            name: "ck_titles_merged_into_not_self",
            table: "titles");

        migrationBuilder.DropIndex(
            name: "ix_songs_merged_into_id",
            table: "songs");

        migrationBuilder.DropCheckConstraint(
            name: "ck_songs_merged_into_not_self",
            table: "songs");

        migrationBuilder.DropIndex(
            name: "ix_persons_merged_into_id",
            table: "persons");

        migrationBuilder.DropCheckConstraint(
            name: "ck_persons_merged_into_not_self",
            table: "persons");

        migrationBuilder.DropIndex(
            name: "ix_artists_merged_into_id",
            table: "artists");

        migrationBuilder.DropCheckConstraint(
            name: "ck_artists_merged_into_not_self",
            table: "artists");

        migrationBuilder.DropColumn(
            name: "merged_into_id",
            table: "titles");

        migrationBuilder.DropColumn(
            name: "merged_into_id",
            table: "songs");

        migrationBuilder.DropColumn(
            name: "merged_into_id",
            table: "persons");

        migrationBuilder.DropColumn(
            name: "merged_into_id",
            table: "artists");
    }
}
