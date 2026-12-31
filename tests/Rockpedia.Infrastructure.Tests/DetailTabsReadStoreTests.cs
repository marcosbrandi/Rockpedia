using Microsoft.EntityFrameworkCore;
using Rockpedia.Domain.Catalog;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

/// <summary>
/// Detail-tab read slices added for the 2026-12-06 tabbed detail pages:
/// Title Releases / Formats, Song Titles and Person Artists.
/// </summary>
public sealed class DetailTabsReadStoreTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);

    private static CatalogDbContext CreateContext() => new(
        new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.CreateVersion7().ToString()).Options);

    [Fact]
    public async Task TitleReleases_ReturnsFormats_AndAppliesVisibility()
    {
        await using var db = CreateContext();
        var artist = Artist.Create("Black Sabbath", Now);
        artist.Publish(Now);
        var type = TitleType.Create("album", "Album", Now);
        var title = Title.Create(artist.Id, type.Id, "Paranoid", Now);
        title.Publish(Now);
        var lp = ReleaseFormat.Create("lp", "LP", 1, Now);
        var cd = ReleaseFormat.Create("cd", "CD", 2, Now);
        var published = Release.Create("Original", null, "GB", Now, "Vertigo", "6360 011");
        published.Publish(Now);
        var draft = Release.Create("Draft reissue", null, null, Now);

        db.AddRange(artist, type, title, lp, cd, published, draft);
        db.AddRange(
            ReleaseTitle.Create(published.Id, title.Id, 1, Now),
            ReleaseTitle.Create(draft.Id, title.Id, 1, Now),
            ReleaseMedium.Create(published.Id, lp.Id, 1, null, Now),
            ReleaseMedium.Create(published.Id, cd.Id, 2, null, Now),
            ReleaseMedium.Create(draft.Id, cd.Id, 1, null, Now));
        await db.SaveChangesAsync();

        var store = new TitleCatalogReadStore(db);
        var publicResult = await store.GetReleasesAsync(title.Id, false, 1, 20, CancellationToken.None);
        var adminResult = await store.GetReleasesAsync(title.Id, true, 1, 20, CancellationToken.None);

        var item = Assert.Single(publicResult.Items);
        Assert.Equal(published.Id, item.Id);
        Assert.Equal(2, item.Formats.Count);
        Assert.Contains(item.Formats, f => f.FormatCode == "lp");
        Assert.Equal(2, adminResult.TotalCount);
    }

    [Fact]
    public async Task SongTitles_ReturnsAppearancesWithArtist_AndAppliesVisibility()
    {
        await using var db = CreateContext();
        var artist = Artist.Create("Deep Purple", Now);
        artist.Publish(Now);
        var type = TitleType.Create("album", "Album", Now);
        var publishedTitle = Title.Create(artist.Id, type.Id, "In Rock", Now);
        publishedTitle.Publish(Now);
        var draftTitle = Title.Create(artist.Id, type.Id, "Unreleased", Now);
        var song = Song.Create("Child in Time", Now);
        song.Publish(Now);

        db.AddRange(artist, type, publishedTitle, draftTitle, song);
        db.AddRange(
            TitleSong.Create(publishedTitle.Id, song.Id, 3, Now),
            TitleSong.Create(draftTitle.Id, song.Id, 1, Now));
        await db.SaveChangesAsync();

        var store = new SongCatalogReadStore(db);
        var publicResult = await store.GetTitlesAsync(song.Id, false, 1, 20, CancellationToken.None);
        var adminResult = await store.GetTitlesAsync(song.Id, true, 1, 20, CancellationToken.None);

        var item = Assert.Single(publicResult.Items);
        Assert.Equal(publishedTitle.Id, item.Id);
        Assert.Equal("Deep Purple", item.ArtistName);
        Assert.Equal(3, item.DefaultPosition);
        Assert.Equal(2, adminResult.TotalCount);
    }

    [Fact]
    public async Task PersonArtists_ReturnsSoloAndLineUpMemberships_AndAppliesVisibility()
    {
        await using var db = CreateContext();
        var soloArtist = Artist.Create("Ozzy Osbourne", Now);
        soloArtist.Publish(Now);
        var band = Artist.Create("Black Sabbath", Now);
        band.Publish(Now);
        var draftBand = Artist.Create("Draft Band", Now);
        var person = Person.Create("John Michael Osbourne", soloArtist.Id, Now);
        person.Publish(Now);
        var lineUp = LineUp.Create(band.Id, "Classic", null, null, Now);
        lineUp.Publish(Now);
        var draftLineUp = LineUp.Create(draftBand.Id, "Draft", null, null, Now);

        db.AddRange(soloArtist, band, draftBand, person, lineUp, draftLineUp);
        db.AddRange(
            LineUpMember.Create(lineUp.Id, person.Id, null, null, Now),
            LineUpMember.Create(draftLineUp.Id, person.Id, null, null, Now));
        await db.SaveChangesAsync();

        var store = new PersonCatalogReadStore(db);
        var publicResult = await store.GetArtistsAsync(person.Id, false, CancellationToken.None);
        var adminResult = await store.GetArtistsAsync(person.Id, true, CancellationToken.None);

        Assert.Equal(2, publicResult.Count);
        Assert.Contains(publicResult, x =>
            x.ArtistId == soloArtist.Id && x.Relationship == "Solo artist");
        Assert.Contains(publicResult, x =>
            x.ArtistId == band.Id && x.Relationship == "Line-up member" &&
            x.LineUpName == "Classic");
        Assert.Equal(3, adminResult.Count);
    }
}
