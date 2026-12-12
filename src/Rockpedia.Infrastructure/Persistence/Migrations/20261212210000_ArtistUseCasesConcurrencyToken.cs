using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Maps the PostgreSQL xmin system column as the optimistic-concurrency
    /// token on catalog tables (slice-2 PR 2.4). xmin already exists on
    /// every table, so this migration intentionally changes no schema; it
    /// only records the model change.
    /// </summary>
    public partial class ArtistUseCasesConcurrencyToken : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
