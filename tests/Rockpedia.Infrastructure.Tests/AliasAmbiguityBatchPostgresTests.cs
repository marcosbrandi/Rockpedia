using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using Rockpedia.Application.Artists;
using Rockpedia.Application.Common;
using Rockpedia.Application.Genres;
using Rockpedia.Application.Persons;
using Rockpedia.Application.Roles;
using Rockpedia.Application.Songs;
using Rockpedia.Application.Titles;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

public sealed class AliasAmbiguityBatchPostgresTests
{
    [Fact]
    public async Task AliasListAmbiguityUsesFixedReaderCommandCountAcrossAllOwnerTypes()
    {
        var baseConnectionString =
            Environment.GetEnvironmentVariable("ROCKPEDIA_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(baseConnectionString))
        {
            return; // PostgreSQL integration is provisioned by the CI workflow.
        }

        var databaseName = $"rockpedia_alias_batch_{Guid.CreateVersion7():N}";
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

            var actor = ActorContext.Admin(
                "alias-batch-postgres-test", Guid.CreateVersion7());
            var unitOfWork = new CatalogUnitOfWork(db);
            var personStore = new PersonStore(db);
            var artistStore = new ArtistStore(db);
            var aliasStore = new AliasStore(db);
            var genreStore = new GenreStore(db);
            var roleStore = new RoleStore(db);
            var personCommands = new PersonCommandHandlers(
                personStore, artistStore, unitOfWork, TimeProvider.System);
            var artistCommands = new ArtistCommandHandlers(
                artistStore, unitOfWork, TimeProvider.System);
            var aliasCommands = new AliasCommandHandlers(
                aliasStore, personStore, artistStore, unitOfWork, TimeProvider.System);
            var aliasQueries = new AliasQueryHandlers(
                aliasStore, personStore, artistStore);
            var genreCommands = new GenreCommandHandlers(
                genreStore, new TitleStore(db), new SongStore(db),
                unitOfWork, TimeProvider.System);
            var genreQueries = new GenreQueryHandlers(
                genreStore, new TitleStore(db), new SongStore(db));
            var roleCommands = new RoleCommandHandlers(
                roleStore, unitOfWork, TimeProvider.System);
            var roleQueries = new RoleQueryHandlers(roleStore);

            var personA = await personCommands.HandleAsync(
                new CreatePersonCommand(actor, "Alias Batch Person A"), CancellationToken.None);
            var personB = await personCommands.HandleAsync(
                new CreatePersonCommand(actor, "Alias Batch Person B"), CancellationToken.None);
            var artistA = await artistCommands.HandleAsync(
                new CreateArtistCommand(actor, "Alias Batch Artist A"), CancellationToken.None);
            var artistB = await artistCommands.HandleAsync(
                new CreateArtistCommand(actor, "Alias Batch Artist B"), CancellationToken.None);
            var genreA = await genreCommands.HandleAsync(
                new CreateGenreCommand(actor, "Alias Batch Genre A", null, null, 1),
                CancellationToken.None);
            var genreB = await genreCommands.HandleAsync(
                new CreateGenreCommand(actor, "Alias Batch Genre B", null, null, 2),
                CancellationToken.None);
            var roleA = await roleCommands.HandleAsync(
                new CreateRoleCommand(actor, "Alias Batch Role A", "performance", null, 1),
                CancellationToken.None);
            var roleB = await roleCommands.HandleAsync(
                new CreateRoleCommand(actor, "Alias Batch Role B", "performance", null, 2),
                CancellationToken.None);

            Assert.True(personA.IsSuccess && personB.IsSuccess);
            Assert.True(artistA.IsSuccess && artistB.IsSuccess);
            Assert.True(genreA.IsSuccess && genreB.IsSuccess);
            Assert.True(roleA.IsSuccess && roleB.IsSuccess);

            for (var index = 1; index <= 12; index++)
            {
                var suffix = index.ToString("D2");
                Assert.True((await aliasCommands.HandleAsync(
                    new AddPersonAliasCommand(actor, personA.Value!.Id,
                        $"Shared Person Alias {suffix}", "stage_name",
                        null, null, null, null), CancellationToken.None)).IsSuccess);
                Assert.True((await aliasCommands.HandleAsync(
                    new AddPersonAliasCommand(actor, personB.Value!.Id,
                        $"Shared Person Alias {suffix}", "stage_name",
                        null, null, null, null), CancellationToken.None)).IsSuccess);

                Assert.True((await aliasCommands.HandleAsync(
                    new AddArtistAliasCommand(actor, artistA.Value!.Id,
                        $"Shared Artist Alias {suffix}", "former_name",
                        null, null, null, null), CancellationToken.None)).IsSuccess);
                Assert.True((await aliasCommands.HandleAsync(
                    new AddArtistAliasCommand(actor, artistB.Value!.Id,
                        $"Shared Artist Alias {suffix}", "former_name",
                        null, null, null, null), CancellationToken.None)).IsSuccess);

                Assert.True((await genreCommands.HandleAsync(
                    new AddGenreAliasCommand(actor, genreA.Value!.Id,
                        $"Shared Genre Alias {suffix}", "synonym", null),
                    CancellationToken.None)).IsSuccess);
                Assert.True((await genreCommands.HandleAsync(
                    new AddGenreAliasCommand(actor, genreB.Value!.Id,
                        $"Shared Genre Alias {suffix}", "synonym", null),
                    CancellationToken.None)).IsSuccess);

                Assert.True((await roleCommands.HandleAsync(
                    new AddRoleAliasCommand(actor, roleA.Value!.Id,
                        $"Shared Role Alias {suffix}", null), CancellationToken.None)).IsSuccess);
                Assert.True((await roleCommands.HandleAsync(
                    new AddRoleAliasCommand(actor, roleB.Value!.Id,
                        $"Shared Role Alias {suffix}", null), CancellationToken.None)).IsSuccess);
            }

            counter.Reset();
            var personList = await aliasQueries.HandleAsync(
                new ListPersonAliasesQuery(actor, personA.Value!.Id), CancellationToken.None);
            Assert.True(personList.IsSuccess);
            Assert.Equal(12, personList.Value!.Count);
            Assert.All(personList.Value, alias => Assert.True(alias.IsAmbiguous));
            Assert.Equal(3, counter.ReaderCommands);

            counter.Reset();
            var artistList = await aliasQueries.HandleAsync(
                new ListArtistAliasesQuery(actor, artistA.Value!.Id), CancellationToken.None);
            Assert.True(artistList.IsSuccess);
            Assert.Equal(12, artistList.Value!.Count);
            Assert.All(artistList.Value, alias => Assert.True(alias.IsAmbiguous));
            Assert.Equal(3, counter.ReaderCommands);

            counter.Reset();
            var genreList = await genreQueries.HandleAsync(
                new ListGenreAliasesQuery(actor, genreA.Value!.Id), CancellationToken.None);
            Assert.True(genreList.IsSuccess);
            Assert.Equal(12, genreList.Value!.Count);
            Assert.All(genreList.Value, alias => Assert.True(alias.IsAmbiguous));
            Assert.Equal(3, counter.ReaderCommands);

            counter.Reset();
            var roleList = await roleQueries.HandleAsync(
                new ListRoleAliasesQuery(actor, roleA.Value!.Id), CancellationToken.None);
            Assert.True(roleList.IsSuccess);
            Assert.Equal(12, roleList.Value!.Count);
            Assert.All(roleList.Value, alias => Assert.True(alias.IsAmbiguous));
            Assert.Equal(3, counter.ReaderCommands);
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
