using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Rockpedia.Application.CatalogReferences;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Catalog;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

public sealed class CatalogReferencePostgresTests
{
    [Fact]
    public async Task MigrationCreatesTypedForeignKeysAndEnforcesActiveUniqueness()
    {
        var baseConnectionString = Environment.GetEnvironmentVariable("ROCKPEDIA_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(baseConnectionString))
            return; // PostgreSQL is provisioned by the CI workflow.

        var databaseName = $"rockpedia_refs_{Guid.CreateVersion7():N}";
        var adminBuilder = new NpgsqlConnectionStringBuilder(baseConnectionString);
        var adminConnectionString = adminBuilder.ConnectionString;
        var databaseBuilder = new NpgsqlConnectionStringBuilder(baseConnectionString)
        {
            Database = databaseName
        };

        await using (var admin = new NpgsqlConnection(adminConnectionString))
        {
            await admin.OpenAsync();
            await using var create = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", admin);
            await create.ExecuteNonQueryAsync();
        }

        try
        {
            var options = new DbContextOptionsBuilder<CatalogDbContext>()
                .UseNpgsql(databaseBuilder.ConnectionString)
                .Options;

            await using var db = new CatalogDbContext(options);
            await db.Database.EnsureCreatedAsync();
            await db.Database.ExecuteSqlRawAsync("DROP TABLE catalog_references");

            // Apply the real migration operations against the existing catalog
            // tables. The repository's historical migration chain has unrelated
            // legacy failures, so this isolates the new migration itself.
            var migrationsAssembly = db.GetService<IMigrationsAssembly>();
            var migrationType = migrationsAssembly.Migrations
                .Single(item => item.Key == "20261220120000_CatalogReferences").Value;
            var migration = migrationsAssembly.CreateMigration(
                migrationType, db.Database.ProviderName!);
            var migrationCommands = db.GetService<IMigrationsSqlGenerator>()
                .Generate(migration.UpOperations, db.Model);
            foreach (var command in migrationCommands)
                await db.Database.ExecuteSqlRawAsync(command.CommandText);

            var now = DateTimeOffset.UtcNow;
            var source = Source.Create("Reference test source", SourceType.Book,
                "Test publisher", 2026, null, now);
            var artist = Artist.Create("Reference Test Artist", now);
            var person = Person.Create("Reference Test Person", null, now);
            var titleType = TitleType.CreateFromSeed(TitleType.Seeds.Single(x => x.Code == "album"), now);
            var title = Title.Create(artist.Id, titleType.Id, "Reference Test Title", now);
            var song = Song.Create("Reference Test Song", now);

            db.AddRange(source, artist, person, titleType, title, song);
            await db.SaveChangesAsync();

            db.CatalogReferences.AddRange(
                CatalogReference.Create(source.Id, "artist", artist.Id, null, null, now),
                CatalogReference.Create(source.Id, "person", person.Id, null, null, now),
                CatalogReference.Create(source.Id, "title", title.Id, null, null, now),
                CatalogReference.Create(source.Id, "song", song.Id, null, null, now));
            await db.SaveChangesAsync();
            Assert.Equal(4, await db.CatalogReferences.CountAsync());

            db.CatalogReferences.Add(
                CatalogReference.Create(source.Id, "artist", artist.Id, null, null, now));
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            db.ChangeTracker.Clear();

            var existing = await db.CatalogReferences.SingleAsync(x => x.ArtistId == artist.Id);
            existing.SoftDelete(now.AddMinutes(1));
            await db.SaveChangesAsync();

            db.CatalogReferences.Add(
                CatalogReference.Create(source.Id, "artist", artist.Id, "replacement", null, now.AddMinutes(2)));
            await db.SaveChangesAsync();
            Assert.Equal(5, await db.CatalogReferences.CountAsync());

            var auditSource = Source.Create("Audited reference source", SourceType.Book,
                "Audit publisher", 2026, null, now.AddMinutes(3));
            db.Sources.Add(auditSource);
            await db.SaveChangesAsync();

            var actor = ActorContext.Admin("postgres-reference-test", Guid.CreateVersion7());
            var commands = new CatalogReferenceCommandHandlers(
                new CatalogReferenceStore(db), new CatalogUnitOfWork(db), TimeProvider.System);
            var auditedCreate = await commands.HandleAsync(
                new CreateCatalogReferenceCommand(actor, auditSource.Id,
                    "artist", artist.Id, "Audit pipeline integration", "page 3"),
                CancellationToken.None);
            Assert.True(auditedCreate.IsSuccess);
            Assert.Contains(await db.AuditEvents.ToListAsync(),
                audit => audit.EntityType == nameof(CatalogReference) &&
                         audit.EntityId == auditedCreate.Value!.Id &&
                         audit.Operation == "create");

            const string invalidConstraintSql = """
                INSERT INTO catalog_references
                    (id, source_id, artist_id, person_id, title_id, song_id, note, locator,
                     is_deleted, created_at_utc, updated_at_utc)
                VALUES
                    ({0}, {1}, NULL, NULL, NULL, NULL,
                     NULL, NULL, false, now(), now())
                """;
            await Assert.ThrowsAsync<PostgresException>(() =>
                db.Database.ExecuteSqlRawAsync(
                    invalidConstraintSql, Guid.CreateVersion7(), source.Id));
        }
        finally
        {
            await using var admin = new NpgsqlConnection(adminConnectionString);
            await admin.OpenAsync();
            await using var terminate = new NpgsqlCommand(
                "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = @database AND pid <> pg_backend_pid()",
                admin);
            terminate.Parameters.AddWithValue("database", databaseName);
            await terminate.ExecuteNonQueryAsync();
            await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{databaseName}\"", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }
}
