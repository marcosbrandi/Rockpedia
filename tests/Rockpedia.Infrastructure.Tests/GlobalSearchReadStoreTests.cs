using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.CatalogSearch;
using Rockpedia.Domain.Catalog;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

public sealed class GlobalSearchReadStoreTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

    private static CatalogDbContext CreateContext() => new(
        new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.CreateVersion7().ToString())
            .Options);

    [Fact]
    public async Task Search_IncludesArtistAndPersonAliases_WithoutDuplicateCanonicalRecords()
    {
        await using var db = CreateContext();
        var artist = Artist.Create("Black Sabbath", Now);
        artist.Publish(Now);
        var person = Person.Create("John Osbourne", null, Now);
        person.Publish(Now);

        db.AddRange(
            artist,
            person,
            ArtistAlias.Create(artist.Id, "The Sabs", ArtistAliasType.Abbreviation,
                null, null, null, null, Now),
            PersonAlias.Create(person.Id, "Ozzy Osbourne", PersonAliasType.StageName,
                null, null, null, null, Now));
        await db.SaveChangesAsync();

        var groups = await new GlobalSearchReadStore(db).SearchAsync(
            "ozzy", "ozzy", null, false, 1, 20, CancellationToken.None);

        var people = Assert.Single(groups.Where(group => group.Type == "person"));
        var result = Assert.Single(people.Items);
        Assert.Equal(person.Id, result.Id);
        Assert.Equal("John Osbourne", result.Name);
        Assert.True(result.MatchedByAlias);
    }

    [Fact]
    public async Task Search_RespectsPublicationAndMergedVisibility()
    {
        await using var db = CreateContext();
        var published = Artist.Create("Deep Purple", Now);
        published.Publish(Now);
        var draft = Artist.Create("Deep Purple Archive", Now);
        var merged = Artist.Create("Deep Purple Mk I", Now);
        merged.MarkMergedInto(published.Id, Now);
        db.AddRange(published, draft, merged);
        await db.SaveChangesAsync();

        var store = new GlobalSearchReadStore(db);
        var publicGroups = await store.SearchAsync(
            "deep purple", "deep purple", "artist", false, 1, 20, CancellationToken.None);
        var adminGroups = await store.SearchAsync(
            "deep purple", "deep purple", "artist", true, 1, 20, CancellationToken.None);

        Assert.Equal(1, Assert.Single(publicGroups).TotalCount);
        Assert.Equal(2, Assert.Single(adminGroups).TotalCount);
        Assert.DoesNotContain(adminGroups.Single().Items, item => item.Id == merged.Id);
    }

    [Fact]
    public async Task Search_PaginatesEachResultGroupDeterministically()
    {
        await using var db = CreateContext();
        var first = Song.Create("Paranoid", Now);
        first.Publish(Now);
        var second = Song.Create("Paranoid Android", Now);
        second.Publish(Now);
        var third = Song.Create("Paranoid City", Now);
        third.Publish(Now);
        db.AddRange(first, second, third);
        await db.SaveChangesAsync();

        var page = await new GlobalSearchReadStore(db).SearchAsync(
            "paranoid", "paranoid", "song", false, 2, 2, CancellationToken.None);

        var group = Assert.Single(page);
        Assert.Equal(3, group.TotalCount);
        Assert.Single(group.Items);
        Assert.Equal("Paranoid City", group.Items[0].Name);
    }
}
