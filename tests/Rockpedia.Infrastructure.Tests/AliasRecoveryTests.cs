using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Common;
using Rockpedia.Application.Persons;
using Rockpedia.Domain.Catalog;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

public sealed class AliasRecoveryTests
{
    [Fact]
    public async Task IncludeDeleted_ListsSoftDeletedAliases_PublicExcludes()
    {
        await using var dbContext = new CatalogDbContext(
            new DbContextOptionsBuilder<CatalogDbContext>()
                .UseInMemoryDatabase(Guid.CreateVersion7().ToString()).Options);
        await dbContext.Database.EnsureCreatedAsync();
        var person = Person.Create("Test Person", null, DateTimeOffset.UtcNow);
        var artist = Artist.Create("Test Artist", DateTimeOffset.UtcNow);
        dbContext.Persons.Add(person);
        dbContext.Artists.Add(artist);
        var personAlias = PersonAlias.Create(person.Id, "Old Name", PersonAliasType.StageName, null, null, null, null, DateTimeOffset.UtcNow);
        var artistAlias = ArtistAlias.Create(artist.Id, "Old Band", ArtistAliasType.FormerName, null, null, null, null, DateTimeOffset.UtcNow);
        personAlias.SoftDelete(DateTimeOffset.UtcNow);
        artistAlias.SoftDelete(DateTimeOffset.UtcNow);
        dbContext.PersonAliases.Add(personAlias);
        dbContext.ArtistAliases.Add(artistAlias);
        await dbContext.SaveChangesAsync();

        var store = new AliasStore(dbContext);
        Assert.Empty(await store.ListPersonAliasesAsync(person.Id, default));
        Assert.Empty(await store.ListArtistAliasesAsync(artist.Id, default));
        Assert.Single(await store.ListPersonAliasesAsync(person.Id, default, includeDeleted: true));
        Assert.Single(await store.ListArtistAliasesAsync(artist.Id, default, includeDeleted: true));
    }
}
