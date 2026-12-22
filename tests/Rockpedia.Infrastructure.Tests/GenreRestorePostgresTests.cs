using Microsoft.EntityFrameworkCore;
using Npgsql;
using Rockpedia.Application.Common;
using Rockpedia.Application.Genres;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

/// <summary>
/// Verifies Genre and GenreAlias partial unique indexes and restore conflicts
/// against PostgreSQL rather than EF Core InMemory.
/// </summary>
public sealed class GenreRestorePostgresTests
{
    [Fact]
    public async Task RestoreGenreAndAliasRejectLiveCollisionsOnPostgres()
    {
        var baseConnectionString =
            Environment.GetEnvironmentVariable("ROCKPEDIA_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(baseConnectionString))
            return;

        var databaseName = $"rockpedia_genre_restore_{Guid.CreateVersion7():N}";
        var adminConnectionString =
            new NpgsqlConnectionStringBuilder(baseConnectionString).ConnectionString;
        var databaseConnectionString =
            new NpgsqlConnectionStringBuilder(baseConnectionString)
            {
                Database = databaseName
            }.ConnectionString;

        await using (var admin = new NpgsqlConnection(adminConnectionString))
        {
            await admin.OpenAsync();
            await using var create = new NpgsqlCommand(
                $"CREATE DATABASE \"{databaseName}\"", admin);
            await create.ExecuteNonQueryAsync();
        }

        try
        {
            var options = new DbContextOptionsBuilder<CatalogDbContext>()
                .UseNpgsql(databaseConnectionString)
                .Options;
            await using var db = new CatalogDbContext(options);
            await db.Database.EnsureCreatedAsync();

            var actor = ActorContext.Admin(
                "postgres-genre-restore-test", Guid.CreateVersion7());
            var store = new GenreStore(db);
            var commands = new GenreCommandHandlers(
                store, new TitleStore(db), new SongStore(db),
                new CatalogUnitOfWork(db), TimeProvider.System);

            var deletedGenre = await commands.HandleAsync(
                new CreateGenreCommand(actor, "Postgres Restore Genre", null, null, 900),
                CancellationToken.None);
            Assert.True(deletedGenre.IsSuccess);
            Assert.True((await commands.HandleAsync(
                new SoftDeleteGenreCommand(actor, deletedGenre.Value!.Id),
                CancellationToken.None)).IsSuccess);

            var replacementGenre = await commands.HandleAsync(
                new CreateGenreCommand(actor, "Postgres Restore Genre", null, null, 901),
                CancellationToken.None);
            Assert.True(replacementGenre.IsSuccess);
            var genreConflict = await commands.HandleAsync(
                new RestoreGenreCommand(actor, deletedGenre.Value.Id),
                CancellationToken.None);
            Assert.Equal(UseCaseStatus.Conflict, genreConflict.Status);

            var deletedAlias = await commands.HandleAsync(
                new AddGenreAliasCommand(
                    actor, replacementGenre.Value!.Id, "Postgres Restore Alias",
                    "synonym", null),
                CancellationToken.None);
            Assert.True(deletedAlias.IsSuccess);
            Assert.True((await commands.HandleAsync(
                new SoftDeleteGenreAliasCommand(actor, deletedAlias.Value!.Id),
                CancellationToken.None)).IsSuccess);

            var replacementAlias = await commands.HandleAsync(
                new AddGenreAliasCommand(
                    actor, replacementGenre.Value.Id, "Postgres Restore Alias",
                    "synonym", null),
                CancellationToken.None);
            Assert.True(replacementAlias.IsSuccess);
            var aliasConflict = await commands.HandleAsync(
                new RestoreGenreAliasCommand(actor, deletedAlias.Value.Id),
                CancellationToken.None);
            Assert.Equal(UseCaseStatus.Conflict, aliasConflict.Status);

            const string duplicateGenreSql = """
                INSERT INTO genres
                    (id, canonical_name, normalized_canonical_name, slug,
                     parent_genre_id, description, display_order, is_active,
                     is_deleted, created_at_utc, updated_at_utc)
                VALUES
                    ({0}, 'Postgres Restore Genre', 'postgres restore genre',
                     'postgres-restore-genre-direct', NULL, NULL, 902, true,
                     false, now(), now())
                """;
            var databaseConstraint = await Assert.ThrowsAsync<PostgresException>(
                () => db.Database.ExecuteSqlRawAsync(
                    duplicateGenreSql, Guid.CreateVersion7()));
            Assert.Equal(PostgresErrorCodes.UniqueViolation, databaseConstraint.SqlState);
        }
        finally
        {
            await using var admin = new NpgsqlConnection(adminConnectionString);
            await admin.OpenAsync();
            await using var terminate = new NpgsqlCommand(
                "SELECT pg_terminate_backend(pid) FROM pg_stat_activity " +
                "WHERE datname = @database AND pid <> pg_backend_pid()", admin);
            terminate.Parameters.AddWithValue("database", databaseName);
            await terminate.ExecuteNonQueryAsync();
            await using var drop = new NpgsqlCommand(
                $"DROP DATABASE IF EXISTS \"{databaseName}\"", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }
}
