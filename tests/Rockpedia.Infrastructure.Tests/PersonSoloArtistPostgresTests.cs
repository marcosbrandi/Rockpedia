using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Rockpedia.Application.Common;
using Rockpedia.Application.Persons;
using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Catalog;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

public sealed class PersonSoloArtistPostgresTests
{
    [Fact]
    public async Task CreateSolo_RollsBackArtistWhenPersonInsertFails()
    {
        var connectionString = Environment.GetEnvironmentVariable("ROCKPEDIA_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return; // PostgreSQL integration is provisioned by the CI workflow.
        }

        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using (var setup = new CatalogDbContext(options))
        {
            await setup.Database.EnsureCreatedAsync();

            var personType = setup.Model.FindEntityType(typeof(Person))!;
            var table = personType.GetTableName()!;
            var schema = personType.GetSchema();
            var qualifiedTable = schema is null
                ? $"\"{table}\""
                : $"\"{schema}\".\"{table}\"";

            await setup.Database.ExecuteSqlRawAsync("""
                CREATE OR REPLACE FUNCTION rockpedia_test_reject_person()
                RETURNS trigger AS $$
                BEGIN
                    RAISE EXCEPTION 'intentional failure for atomicity test'
                        USING ERRCODE = 'P0001';
                END;
                $$ LANGUAGE plpgsql;
                """);
            await setup.Database.ExecuteSqlRawAsync($"""
                CREATE TRIGGER rockpedia_test_reject_person_insert
                BEFORE INSERT ON {qualifiedTable}
                FOR EACH ROW EXECUTE FUNCTION rockpedia_test_reject_person();
                """);
        }

        await using (var db = new CatalogDbContext(options))
        {
            var handler = new PersonCommandHandlers(
                new PersonStore(db), new ArtistStore(db),
                new CatalogUnitOfWork(db), TimeProvider.System);
            var actor = ActorContext.Admin("postgres-integration-test", Guid.CreateVersion7());

            await Assert.ThrowsAsync<DbUpdateException>(() => handler.HandleAsync(
                new CreatePersonCommand(actor, "Atomicity Test", SoloArtistName: "Atomicity Test"),
                CancellationToken.None));
        }

        await using (var verification = new CatalogDbContext(options))
        {
            Assert.Equal(0, await verification.Artists.CountAsync());
            Assert.Equal(0, await verification.Persons.CountAsync());
            Assert.Equal(0, await verification.AuditEvents.CountAsync());
        }
    }
}
