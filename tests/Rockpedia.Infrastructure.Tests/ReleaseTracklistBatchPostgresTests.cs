using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using Rockpedia.Application.Common;
using Rockpedia.Application.Releases;
using Rockpedia.Domain.Catalog;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

public sealed class ReleaseTracklistBatchPostgresTests
{
    [Fact]
    public async Task TracklistReadUsesFixedQueryCountAndPreservesPublicAndAdminVisibility()
    {
        var baseConnectionString =
            Environment.GetEnvironmentVariable("ROCKPEDIA_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(baseConnectionString))
        {
            return; // PostgreSQL is provisioned by the CI workflow.
        }

        var databaseName = $"rockpedia_tracklist_{Guid.CreateVersion7():N}";
        var adminConnectionString =
            new NpgsqlConnectionStringBuilder(baseConnectionString).ConnectionString;
        var databaseBuilder = new NpgsqlConnectionStringBuilder(baseConnectionString)
        {
            Database = databaseName,
        };

        await using (var admin = new NpgsqlConnection(adminConnectionString))
        {
            await admin.OpenAsync();
            await using var create =
                new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", admin);
            await create.ExecuteNonQueryAsync();
        }

        try
        {
            var counter = new ReaderCommandCounter();
            var options = new DbContextOptionsBuilder<CatalogDbContext>()
                .UseNpgsql(databaseBuilder.ConnectionString)
                .AddInterceptors(counter)
                .Options;

            await using var db = new CatalogDbContext(options);
            await db.Database.EnsureCreatedAsync();

            var now = DateTimeOffset.UtcNow;
            var titleType = await db.TitleTypes.SingleAsync(type => type.Code == "album");

            var artist = Artist.Create("Batch Query Artist", now);
            artist.Publish(now);
            var unpublishedArtist = Artist.Create("Unpublished Track Artist", now);

            var song = Song.Create("Batch Query Song", now);
            song.Publish(now);

            var title = Title.Create(artist.Id, titleType.Id, "Batch Query Title", now);
            title.Publish(now);
            var unpublishedTitle = Title.Create(
                artist.Id, titleType.Id, "Unpublished Batch Title", now);

            var recording = Recording.Create(song.Id, "Studio", now);
            recording.Publish(now);
            var version = RecordingVersion.CreateDefault(recording.Id, now);

            var unpublishedRecording = Recording.Create(song.Id, "Unpublished", now);
            var unpublishedVersion =
                RecordingVersion.CreateDefault(unpublishedRecording.Id, now);

            var release = Release.Create("Batch Query Release", null, null, now);
            release.Publish(now);
            var format = await db.ReleaseFormats.SingleAsync(item => item.Code == "lp");
            var medium = ReleaseMedium.Create(
                release.Id, format.Id, 1, "Side A", now);
            var smallMedium = ReleaseMedium.Create(
                release.Id, format.Id, 2, "Side B", now);

            db.AddRange(
                artist, unpublishedArtist, song, title, unpublishedTitle,
                recording, version, unpublishedRecording, unpublishedVersion,
                release, medium, smallMedium,
                ReleaseTitle.Create(release.Id, title.Id, 1, now),
                ReleaseTitle.Create(release.Id, unpublishedTitle.Id, 2, now));

            for (var position = 1; position <= 20; position++)
            {
                var track = Track.Create(
                    medium.Id, release.Id, title.Id, version.Id, position, now);
                db.Add(track);
                db.Add(TrackArtist.Create(track.Id, artist.Id, 1, now));
            }

            var smallTrack = Track.Create(
                smallMedium.Id, release.Id, title.Id, version.Id, 1, now);
            db.Add(smallTrack);
            db.Add(TrackArtist.Create(smallTrack.Id, artist.Id, 1, now));

            var unpublishedRecordingTrack = Track.Create(
                medium.Id, release.Id, title.Id, unpublishedVersion.Id, 21, now);
            var unpublishedTitleTrack = Track.Create(
                medium.Id, release.Id, unpublishedTitle.Id, version.Id, 22, now);
            var unpublishedArtistTrack = Track.Create(
                medium.Id, release.Id, title.Id, version.Id, 23, now);
            db.AddRange(
                unpublishedRecordingTrack, unpublishedTitleTrack,
                unpublishedArtistTrack,
                TrackArtist.Create(unpublishedRecordingTrack.Id, artist.Id, 1, now),
                TrackArtist.Create(unpublishedTitleTrack.Id, artist.Id, 1, now),
                TrackArtist.Create(unpublishedArtistTrack.Id, unpublishedArtist.Id, 1, now));
            await db.SaveChangesAsync();

            var queries = new ReleaseQueryHandlers(
                new ReleaseStore(db),
                new RecordingStore(db),
                new TitleStore(db),
                new ArtistStore(db));

            counter.Reset();
            var singleTrackResult = await queries.HandleAsync(
                new ListTracksQuery(null, smallMedium.Id), CancellationToken.None);

            Assert.True(singleTrackResult.IsSuccess);
            Assert.Single(singleTrackResult.Value!);
            Assert.Equal(4, counter.ReaderCommands);

            counter.Reset();
            var publicResult = await queries.HandleAsync(
                new ListTracksQuery(null, medium.Id), CancellationToken.None);

            Assert.True(publicResult.IsSuccess);
            Assert.Equal(21, publicResult.Value!.Count);
            Assert.Equal(4, counter.ReaderCommands);
            Assert.Equal(
                Enumerable.Range(1, 20),
                publicResult.Value.Take(20).Select(track => track.Position));
            Assert.Empty(publicResult.Value.Single(track => track.Position == 23).Artists);

            counter.Reset();
            var adminResult = await queries.HandleAsync(
                new ListTracksQuery(
                    ActorContext.Admin("tracklist-batch-test", Guid.CreateVersion7()),
                    medium.Id),
                CancellationToken.None);

            Assert.True(adminResult.IsSuccess);
            Assert.Equal(23, adminResult.Value!.Count);
            Assert.Equal(4, counter.ReaderCommands);
            Assert.Single(adminResult.Value.Single(
                track => track.Position == 23).Artists);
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
