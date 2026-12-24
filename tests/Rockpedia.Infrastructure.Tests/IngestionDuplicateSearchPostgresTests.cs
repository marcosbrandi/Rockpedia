using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using Rockpedia.Application.Ingestion;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

/// <summary>
/// Verifies that ingestion duplicate candidates for many terms are retrieved
/// with one PostgreSQL reader command per entity type, while preserving the
/// original per-term Contains, ordering and Take(20) search behavior.
/// </summary>
public sealed class IngestionDuplicateSearchPostgresTests
{
    [Fact]
    public async Task BatchSearch_UsesOneReaderCommandPerEntityTypeAndPreservesPerTermLimit()
    {
        var baseConnectionString =
            Environment.GetEnvironmentVariable("ROCKPEDIA_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(baseConnectionString))
            return;

        var databaseName = $"rockpedia_ingestion_search_{Guid.CreateVersion7():N}";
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
            var counter = new ReaderCommandCounter();
            var options = new DbContextOptionsBuilder<CatalogDbContext>()
                .UseNpgsql(databaseConnectionString)
                .AddInterceptors(counter)
                .Options;
            await using var db = new CatalogDbContext(options);
            await db.Database.EnsureCreatedAsync();

            var now = new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
            var artist = Artist.Create("Ingestion Search Artist", now);
            var albumType = TitleType.CreateFromSeed(
                TitleType.Seeds.Single(seed => seed.Code == "album"), now);
            db.Artists.Add(artist);
            db.TitleTypes.Add(albumType);
            db.Titles.AddRange(
                Title.Create(artist.Id, albumType.Id, "Moving Pictures", now),
                Title.Create(artist.Id, albumType.Id, "Permanent Waves", now));
            db.Songs.AddRange(
                Song.Create("Tom Sawyer", now),
                Song.Create("Limelight", now));

            for (var index = 0; index < 20; index++)
            {
                var prefix = index < 10
                    ? $"A{index}"
                    : $"B{index - 10}";
                db.Persons.Add(Person.Create($"{prefix} Geddy Lee", null, now));
            }

            db.Persons.AddRange(
                Person.Create("Geddy Lee", null, now),
                Person.Create("Alex Lifeson", null, now));
            await db.SaveChangesAsync();

            var store = new IngestionStore(db);
            var cancellationToken = CancellationToken.None;

            counter.Reset();
            var people = await store.SearchCatalogBatchAsync(
                "person",
                ["Geddy Lee", "Alex Lifeson", "geddy lee", "  Geddy Lee  "],
                cancellationToken);

            Assert.Equal(1, counter.ReaderCommands);
            Assert.Equal(20, people.Count(candidate => candidate.SearchTerm == "Geddy Lee"));
            Assert.DoesNotContain(people, candidate =>
                candidate.SearchTerm == "Geddy Lee" && candidate.Match.Name == "Geddy Lee");
            Assert.Contains(people, candidate =>
                candidate.SearchTerm == "Alex Lifeson" && candidate.Match.Name == "Alex Lifeson");
            Assert.DoesNotContain(people, candidate => candidate.SearchTerm == "geddy lee");

            counter.Reset();
            var titles = await store.SearchCatalogBatchAsync(
                "title", ["Moving Pictures", "Permanent Waves"], cancellationToken);
            Assert.Equal(1, counter.ReaderCommands);
            Assert.Equal(2, titles.Count);

            counter.Reset();
            var songs = await store.SearchCatalogBatchAsync(
                "song", ["Tom Sawyer", "Limelight"], cancellationToken);
            Assert.Equal(1, counter.ReaderCommands);
            Assert.Equal(2, songs.Count);

            counter.Reset();
            var empty = await store.SearchCatalogBatchAsync(
                "person", [], cancellationToken);
            Assert.Empty(empty);
            Assert.Equal(0, counter.ReaderCommands);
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

    private sealed class ReaderCommandCounter : DbCommandInterceptor
    {
        private int _readerCommands;

        public int ReaderCommands => Volatile.Read(ref _readerCommands);

        public void Reset() => Interlocked.Exchange(ref _readerCommands, 0);

        public override InterceptionResult<DbDataReader> ReaderExecuting(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result)
        {
            Interlocked.Increment(ref _readerCommands);
            return result;
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _readerCommands);
            return ValueTask.FromResult(result);
        }
    }
}
