using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.ArtistCatalog;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Catalog;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

public sealed class ArtistCatalogReadStoreTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

    private static CatalogDbContext CreateContext() => new(
        new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.CreateVersion7().ToString())
            .Options);

    [Fact]
    public async Task Discography_UsesOwnedTitlesAndPublicVisibility()
    {
        await using var db = CreateContext();
        var artist = Artist.Create("Black Sabbath", Now);
        artist.Publish(Now);
        var type = TitleType.Create("album", "Album", Now);
        var published = Title.Create(artist.Id, type.Id, "Paranoid", Now);
        published.Publish(Now);
        var draft = Title.Create(artist.Id, type.Id, "Unreleased", Now);

        db.AddRange(artist, type, published, draft);
        await db.SaveChangesAsync();

        var store = new ArtistCatalogReadStore(db);
        var publicResult = await store.GetDiscographyAsync(
            artist.Id, includeUnpublished: false, 1, 20, CancellationToken.None);
        var adminResult = await store.GetDiscographyAsync(
            artist.Id, includeUnpublished: true, 1, 20, CancellationToken.None);

        Assert.Equal(1, publicResult.TotalCount);
        Assert.Equal("Paranoid", Assert.Single(publicResult.Items).Name);
        Assert.Equal(2, adminResult.TotalCount);
    }

    [Fact]
    public async Task Songbook_DeduplicatesSongsAndKeepsOnlyVisibleTitleAppearances()
    {
        await using var db = CreateContext();
        var artist = Artist.Create("Deep Purple", Now);
        artist.Publish(Now);
        var type = TitleType.Create("album", "Album", Now);
        var firstTitle = Title.Create(artist.Id, type.Id, "In Rock", Now);
        firstTitle.Publish(Now);
        var secondTitle = Title.Create(artist.Id, type.Id, "Fireball", Now);
        secondTitle.Publish(Now);
        var draftTitle = Title.Create(artist.Id, type.Id, "Archive", Now);
        var song = Song.Create("Child in Time", Now);
        song.Publish(Now);
        var draftSong = Song.Create("Unreleased Jam", Now);

        db.AddRange(artist, type, firstTitle, secondTitle, draftTitle, song, draftSong);
        db.AddRange(
            TitleSong.Create(firstTitle.Id, song.Id, 1, Now),
            TitleSong.Create(secondTitle.Id, song.Id, 2, Now),
            TitleSong.Create(draftTitle.Id, song.Id, 1, Now),
            TitleSong.Create(firstTitle.Id, draftSong.Id, 2, Now));
        await db.SaveChangesAsync();

        var store = new ArtistCatalogReadStore(db);
        var publicResult = await store.GetSongbookAsync(
            artist.Id, includeUnpublished: false, 1, 20, CancellationToken.None);
        var adminResult = await store.GetSongbookAsync(
            artist.Id, includeUnpublished: true, 1, 20, CancellationToken.None);

        var publicSong = Assert.Single(publicResult.Items);
        Assert.Equal("Child in Time", publicSong.Name);
        Assert.Equal(2, publicSong.AppearsOn.Count);
        Assert.Equal(1, publicResult.TotalCount);

        var adminSong = Assert.Single(adminResult.Items.Where(item => item.Id == song.Id));
        Assert.Equal(3, adminSong.AppearsOn.Count);
        Assert.Equal(2, adminResult.TotalCount);
    }

    [Fact]
    public async Task DiscographyAndSongbook_HideUnpublishedArtistFromPublic()
    {
        await using var db = CreateContext();
        var artist = Artist.Create("Draft Artist", Now);
        db.Artists.Add(artist);
        await db.SaveChangesAsync();

        var handlers = new ArtistCatalogQueryHandlers(
            new ArtistStore(db),
            new ArtistCatalogReadStore(db));

        var discography = await handlers.HandleAsync(
            new GetArtistDiscographyQuery(null, artist.Id, 1, 20),
            CancellationToken.None);
        var songbook = await handlers.HandleAsync(
            new GetArtistSongbookQuery(null, artist.Id, 1, 20),
            CancellationToken.None);

        Assert.Equal(UseCaseStatus.NotFound, discography.Status);
        Assert.Equal(UseCaseStatus.NotFound, songbook.Status);
    }
}
