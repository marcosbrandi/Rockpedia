using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations;

[DbContext(typeof(CatalogDbContext))]
[Migration("20261217110000_CommentModerationRemovalAndLength")]
public sealed class CommentModerationRemovalAndLength : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DO $$
            BEGIN
                IF EXISTS (SELECT 1 FROM comments WHERE char_length(body) > 2000) THEN
                    RAISE EXCEPTION 'Cannot apply P2-17 comment length limit: existing comments exceed 2000 characters. Review and resolve these records before retrying.';
                END IF;
            END $$;
            """);

        migrationBuilder.DropCheckConstraint(
            name: "ck_comments_moderation_state",
            table: "comments");
        migrationBuilder.AddCheckConstraint(
            name: "ck_comments_moderation_state",
            table: "comments",
            sql: "moderation_state IN ('visible', 'hidden', 'removed')");

        migrationBuilder.DropCheckConstraint(
            name: "ck_comments_body_length",
            table: "comments");
        migrationBuilder.AddCheckConstraint(
            name: "ck_comments_body_length",
            table: "comments",
            sql: "char_length(body) BETWEEN 1 AND 2000");

        migrationBuilder.AlterColumn<string>(
            name: "body",
            table: "comments",
            type: "character varying(2000)",
            maxLength: 2000,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(4000)",
            oldMaxLength: 4000);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "body",
            table: "comments",
            type: "character varying(4000)",
            maxLength: 4000,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(2000)",
            oldMaxLength: 2000);

        migrationBuilder.DropCheckConstraint(
            name: "ck_comments_moderation_state",
            table: "comments");
        migrationBuilder.AddCheckConstraint(
            name: "ck_comments_moderation_state",
            table: "comments",
            sql: "moderation_state IN ('visible', 'hidden')");

        migrationBuilder.DropCheckConstraint(
            name: "ck_comments_body_length",
            table: "comments");
        migrationBuilder.AddCheckConstraint(
            name: "ck_comments_body_length",
            table: "comments",
            sql: "char_length(body) BETWEEN 1 AND 4000");
    }
}
