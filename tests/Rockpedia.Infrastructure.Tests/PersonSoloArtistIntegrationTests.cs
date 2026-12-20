using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Common;
using Rockpedia.Application.Persons;
using Rockpedia.Domain.Auditing;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

public sealed class PersonSoloArtistIntegrationTests
{
    [Fact]
    public async Task CreateSolo_PersistsBothEntitiesAndAContinuousAuditChain()
    {
        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.CreateVersion7().ToString())
            .Options;
        await using var db = new CatalogDbContext(options);
        var handler = new PersonCommandHandlers(
            new PersonStore(db), new ArtistStore(db),
            new CatalogUnitOfWork(db), TimeProvider.System);
        var actor = ActorContext.Admin("integration-test", Guid.CreateVersion7());

        var result = await handler.HandleAsync(
            new CreatePersonCommand(actor, "Peter Green", SoloArtistName: "Peter Green"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        var person = await db.Persons.AsNoTracking().SingleAsync();
        var artist = await db.Artists.AsNoTracking().SingleAsync();
        Assert.Equal(artist.Id, person.ArtistId);
        Assert.Equal(result.Value!.Id, person.Id);
        Assert.Equal("draft", artist.Status.ToString().ToLowerInvariant());
        Assert.Equal("draft", person.Status.ToString().ToLowerInvariant());

        var audit = await db.AuditEvents.AsNoTracking()
            .OrderBy(e => e.Sequence).ToListAsync();
        Assert.Equal(2, audit.Count);
        Assert.Equal([1L, 2L], audit.Select(e => e.Sequence));
        Assert.Equal(nameof(Rockpedia.Domain.Catalog.Artist), audit[0].EntityType);
        Assert.Equal(artist.Id, audit[0].EntityId);
        Assert.Equal(nameof(Rockpedia.Domain.Catalog.Person), audit[1].EntityType);
        Assert.Equal(person.Id, audit[1].EntityId);
        Assert.Equal(audit[0].RowHash, audit[1].PreviousHash);
        Assert.All(audit, e => Assert.True(e.HasValidRowHash()));
    }
}
