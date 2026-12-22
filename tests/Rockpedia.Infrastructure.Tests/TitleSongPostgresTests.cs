using Microsoft.EntityFrameworkCore;
using Npgsql;
using Rockpedia.Application.Artists;
using Rockpedia.Application.Common;
using Rockpedia.Application.Songs;
using Rockpedia.Application.TitleSongs;
using Rockpedia.Application.TitleTypes;
using Rockpedia.Application.Titles;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

/// <summary>
/// Exercises TitleSong's partial unique indexes, soft-delete reuse and
/// restore conflict translation using a real PostgreSQL database.
/// </summary>
public sealed class TitleSongPostgresTests
{
    [Fact]
    public async Task TrackUniquenessSoftDeleteAndRestoreUsePostgresConstraints()
    {
        var baseConnectionString =
            Environment.GetEnvironmentVariable("ROCKPEDIA_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(baseConnectionString))
            return;

        var databaseName = $"rockpedia_title_song_{Guid.CreateVersion7():N}";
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
                "postgres-title-song-test", Guid.CreateVersion7());
            var unitOfWork = new CatalogUnitOfWork(db);
            var artistStore = new ArtistStore(db);
            var titleStore = new TitleStore(db);
            var songStore = new SongStore(db);
            var titleSongStore = new TitleSongStore(db);

            var artistCommands = new ArtistCommandHandlers(
                artistStore, unitOfWork, TimeProvider.System);
            var titleTypeQueries = new TitleTypeQueryHandlers(new TitleTypeStore(db));
            var titleCommands = new TitleCommandHandlers(
                titleStore, artistStore, new TitleTypeStore(db),
                new LineUpStore(db), unitOfWork, TimeProvider.System);
            var songCommands = new SongCommandHandlers(
                songStore, unitOfWork, TimeProvider.System);
            var trackCommands = new TitleSongCommandHandlers(
                titleSongStore, titleStore, songStore, unitOfWork, TimeProvider.System);

            var artist = await artistCommands.HandleAsync(
                new CreateArtistCommand(actor, "Postgres Track Test Artist"),
                CancellationToken.None);
            Assert.True(artist.IsSuccess);
            var albumType = (await titleTypeQueries.HandleAsync(
                new ListTitleTypesQuery(actor), CancellationToken.None))
                .Value!.Single(item => item.Code == "album");
            var title = await titleCommands.HandleAsync(
                new CreateTitleCommand(
                    actor, artist.Value!.Id, albumType.Id, "Postgres Track Test Album"),
                CancellationToken.None);
            Assert.True(title.IsSuccess);

            var firstSong = await songCommands.HandleAsync(
                new CreateSongCommand(actor, "Postgres Track One"), CancellationToken.None);
            var secondSong = await songCommands.HandleAsync(
                new CreateSongCommand(actor, "Postgres Track Two"), CancellationToken.None);
            Assert.True(firstSong.IsSuccess);
            Assert.True(secondSong.IsSuccess);

            var firstTrack = await trackCommands.HandleAsync(
                new AddTitleSongCommand(
                    actor, title.Value!.Id, firstSong.Value!.Id, 1),
                CancellationToken.None);
            Assert.True(firstTrack.IsSuccess);

            var duplicateSong = await trackCommands.HandleAsync(
                new AddTitleSongCommand(
                    actor, title.Value.Id, firstSong.Value.Id, 2),
                CancellationToken.None);
            Assert.Equal(UseCaseStatus.Conflict, duplicateSong.Status);
            // A failed unit of work is request-scoped; discard its pending
            // tracked changes before simulating the next request.
            db.ChangeTracker.Clear();

            var duplicatePosition = await trackCommands.HandleAsync(
                new AddTitleSongCommand(
                    actor, title.Value.Id, secondSong.Value!.Id, 1),
                CancellationToken.None);
            Assert.Equal(UseCaseStatus.Conflict, duplicatePosition.Status);
            db.ChangeTracker.Clear();

            Assert.True((await trackCommands.HandleAsync(
                new SoftDeleteTitleSongCommand(actor, firstTrack.Value!.Id),
                CancellationToken.None)).IsSuccess);

            var replacementTrack = await trackCommands.HandleAsync(
                new AddTitleSongCommand(
                    actor, title.Value.Id, firstSong.Value.Id, 1),
                CancellationToken.None);
            Assert.True(replacementTrack.IsSuccess);

            var restoreConflict = await trackCommands.HandleAsync(
                new RestoreTitleSongCommand(actor, firstTrack.Value.Id),
                CancellationToken.None);
            Assert.Equal(UseCaseStatus.Conflict, restoreConflict.Status);

            const string duplicateTrackSql = """
                INSERT INTO title_songs
                    (id, title_id, song_id, default_position, is_deleted,
                     created_at_utc, updated_at_utc)
                VALUES
                    ({0}, {1}, {2}, 1, false, now(), now())
                """;
            var databaseConstraint = await Assert.ThrowsAsync<PostgresException>(
                () => db.Database.ExecuteSqlRawAsync(
                    duplicateTrackSql, Guid.CreateVersion7(),
                    title.Value.Id, secondSong.Value.Id));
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
