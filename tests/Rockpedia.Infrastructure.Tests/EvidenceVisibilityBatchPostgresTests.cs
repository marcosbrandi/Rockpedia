using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using Rockpedia.Domain.Catalog;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

public sealed class EvidenceVisibilityBatchPostgresTests
{
    [Fact]
    public async Task SourceEvidenceVisibilityUsesBoundedQueriesAndPreservesVisibility()
    {
        var connection = Environment.GetEnvironmentVariable("ROCKPEDIA_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(connection))
            return;

        var databaseName = $"rockpedia_evidence_{Guid.CreateVersion7():N}";
        var adminConnection = new NpgsqlConnectionStringBuilder(connection).ConnectionString;
        var database = new NpgsqlConnectionStringBuilder(connection) { Database = databaseName };
        await using (var admin = new NpgsqlConnection(adminConnection))
        {
            await admin.OpenAsync();
            await using var create = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", admin);
            await create.ExecuteNonQueryAsync();
        }

        try
        {
            var counter = new ReaderCommandCounter();
            var options = new DbContextOptionsBuilder<CatalogDbContext>()
                .UseNpgsql(database.ConnectionString).AddInterceptors(counter).Options;
            await using var db = new CatalogDbContext(options);
            await db.Database.EnsureCreatedAsync();
            var now = DateTimeOffset.UtcNow;
            var source = Source.Create("Evidence batch source", SourceType.Book, null, null, null, now);
            var artist = Artist.Create("Evidence artist", now);
            artist.Publish(now);
            var person = Person.Create("Evidence person", null, now);
            var role = Role.Create("Evidence role", RoleCategory.Production, null, 1, now);
            person.Publish(now);
            var type = await db.TitleTypes.SingleAsync(x => x.Code == "album");
            db.AddRange(source, artist, person, role);
            var evidence = new List<Evidence>();
            var credits = new List<TitleCredit>();
            for (var i = 0; i < 14; i++)
            {
                var title = Title.Create(artist.Id, type.Id, $"Evidence title {i}", now);
                if (i != 12) title.Publish(now);
                if (i == 13) title.SoftDelete(now);
                var credit = TitleCredit.Create(title.Id, person.Id, role.Id, null, null, 1, now);
                db.AddRange(title, credit);
                credits.Add(credit);
                var row = Evidence.Create(source.Id, EvidenceTargetType.TitleCredit, credit.Id, null, null, now);
                db.Evidence.Add(row);
                evidence.Add(row);
            }
            await db.SaveChangesAsync();

            // Exercise every typed target branch in VisibleTargetIds and the
            // grouped source-evidence batch query, not only TitleCredit.
            var typedEvidenceSource = Source.Create(
                "Evidence typed-target source", SourceType.Book, null, null, null, now);
            var lineUp = LineUp.Create(artist.Id, "Evidence line-up", null, null, now);
            lineUp.Publish(now);
            var lineUpMember = LineUpMember.Create(
                lineUp.Id, person.Id, null, null, now);
            var song = Song.Create("Evidence song", now);
            song.Publish(now);
            var songCredit = SongCredit.Create(
                song.Id, person.Id, role.Id, null, null, 1, now);
            var recording = Recording.Create(song.Id, "Evidence recording", now);
            recording.Publish(now);
            var recordingCredit = RecordingCredit.Create(
                recording.Id, person.Id, role.Id, null, null, 1, now);
            var activityPeriod = PersonActivityPeriod.Create(
                person.Id, null, null, null, false, null, now);

            db.AddRange(
                typedEvidenceSource, lineUp, lineUpMember, song, songCredit,
                recording, recordingCredit, activityPeriod);
            db.Evidence.AddRange(
                Evidence.Create(typedEvidenceSource.Id, EvidenceTargetType.LineUpMember,
                    lineUpMember.Id, null, null, now),
                Evidence.Create(typedEvidenceSource.Id, EvidenceTargetType.SongCredit,
                    songCredit.Id, null, null, now),
                Evidence.Create(typedEvidenceSource.Id, EvidenceTargetType.RecordingCredit,
                    recordingCredit.Id, null, null, now),
                Evidence.Create(typedEvidenceSource.Id, EvidenceTargetType.PersonActivityPeriod,
                    activityPeriod.Id, null, null, now));
            await db.SaveChangesAsync();

            var store = new SourceStore(db);
            counter.Reset();
            var visible = await store.ListEvidenceBySourceAsync(source.Id, false, CancellationToken.None);
            Assert.Equal(12, visible.Count);
            Assert.Equal(2, counter.ReaderCommands);
            Assert.DoesNotContain(visible, row => row.Evidence.Id == evidence[12].Id || row.Evidence.Id == evidence[13].Id);
            Assert.True(await store.TargetIsVisibleAsync(EvidenceTargetType.TitleCredit, credits[12].Id, true, CancellationToken.None));
            Assert.False(await store.TargetIsVisibleAsync(EvidenceTargetType.TitleCredit, credits[13].Id, true, CancellationToken.None));

            counter.Reset();
            var all = await store.ListEvidenceBySourceAsync(source.Id, true, CancellationToken.None);
            Assert.Equal(14, all.Count);
            Assert.Equal(1, counter.ReaderCommands);

            foreach (var row in evidence.Skip(1)) row.SoftDelete(now);
            await db.SaveChangesAsync();
            counter.Reset();
            var single = await store.ListEvidenceBySourceAsync(source.Id, false, CancellationToken.None);
            Assert.Single(single);
            Assert.Equal(2, counter.ReaderCommands);
            counter.Reset();
            var empty = await store.ListEvidenceBySourceAsync(Guid.CreateVersion7(), false, CancellationToken.None);
            Assert.Empty(empty);
            Assert.Equal(1, counter.ReaderCommands);

            counter.Reset();
            var typedRows = await store.ListEvidenceBySourceAsync(
                typedEvidenceSource.Id, false, CancellationToken.None);
            Assert.Equal(4, typedRows.Count);
            Assert.Equal(5, counter.ReaderCommands);

            Assert.True(await store.TargetIsVisibleAsync(
                EvidenceTargetType.LineUpMember, lineUpMember.Id, false, CancellationToken.None));
            Assert.True(await store.TargetIsVisibleAsync(
                EvidenceTargetType.LineUpMember, lineUpMember.Id, true, CancellationToken.None));
            Assert.True(await store.TargetIsVisibleAsync(
                EvidenceTargetType.SongCredit, songCredit.Id, false, CancellationToken.None));
            Assert.True(await store.TargetIsVisibleAsync(
                EvidenceTargetType.SongCredit, songCredit.Id, true, CancellationToken.None));
            Assert.True(await store.TargetIsVisibleAsync(
                EvidenceTargetType.RecordingCredit, recordingCredit.Id, false, CancellationToken.None));
            Assert.True(await store.TargetIsVisibleAsync(
                EvidenceTargetType.RecordingCredit, recordingCredit.Id, true, CancellationToken.None));
            Assert.True(await store.TargetIsVisibleAsync(
                EvidenceTargetType.PersonActivityPeriod, activityPeriod.Id, false, CancellationToken.None));
            Assert.True(await store.TargetIsVisibleAsync(
                EvidenceTargetType.PersonActivityPeriod, activityPeriod.Id, true, CancellationToken.None));
        }
        finally
        {
            await using var admin = new NpgsqlConnection(adminConnection);
            await admin.OpenAsync();
            await using var terminate = new NpgsqlCommand(
                "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = @database AND pid <> pg_backend_pid()", admin);
            terminate.Parameters.AddWithValue("database", databaseName);
            await terminate.ExecuteNonQueryAsync();
            await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{databaseName}\"", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }

    private sealed class ReaderCommandCounter : DbCommandInterceptor
    {
        private int _count;
        public int ReaderCommands => Volatile.Read(ref _count);
        public void Reset() => Interlocked.Exchange(ref _count, 0);
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _count);
            return ValueTask.FromResult(result);
        }
    }
}
