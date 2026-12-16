using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Common;
using Rockpedia.Application.PersonCatalog;
using Rockpedia.Domain.Catalog;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

public sealed class PersonCatalogReadStoreTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

    private static CatalogDbContext CreateContext() => new(
        new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.CreateVersion7().ToString()).Options);

    [Fact]
    public async Task Discography_UnionsTitleAndSongCredits_DeduplicatesTitles_AndAppliesVisibility()
    {
        await using var db = CreateContext();
        var artist = Artist.Create("Black Sabbath", Now);
        artist.Publish(Now);
        var type = TitleType.Create("album", "Album", Now);
        var titleCreditOnly = Title.Create(artist.Id, type.Id, "Paranoid", Now);
        titleCreditOnly.Publish(Now);
        var songCreditTitle = Title.Create(artist.Id, type.Id, "Master of Reality", Now);
        songCreditTitle.Publish(Now);
        var hiddenTitle = Title.Create(artist.Id, type.Id, "Unreleased", Now);
        var person = Person.Create("John Michael Osbourne", null, Now);
        person.Publish(Now);
        var role = Role.Create("producer", RoleCategory.Production, null, 1, Now);
        var song = Song.Create("War Pigs", Now);
        song.Publish(Now);
        var secondSong = Song.Create("Iron Man", Now);
        secondSong.Publish(Now);
        var mergedSong = Song.Create("Merged Song", Now);
        mergedSong.MarkMergedInto(song.Id, Now);
        var mergedSongTitle = Title.Create(artist.Id, type.Id, "Merged Song Appearance", Now);
        mergedSongTitle.Publish(Now);

        db.AddRange(artist, type, titleCreditOnly, songCreditTitle, hiddenTitle,
            mergedSongTitle, person, role, song, secondSong, mergedSong);
        db.AddRange(
            TitleSong.Create(songCreditTitle.Id, song.Id, 1, Now),
            TitleSong.Create(songCreditTitle.Id, secondSong.Id, 2, Now),
            TitleSong.Create(hiddenTitle.Id, song.Id, 1, Now),
            TitleSong.Create(mergedSongTitle.Id, mergedSong.Id, 1, Now),
            TitleCredit.Create(titleCreditOnly.Id, person.Id, role.Id, null, null, 1, Now),
            SongCredit.Create(song.Id, person.Id, role.Id, null, null, 1, Now),
            SongCredit.Create(secondSong.Id, person.Id, role.Id, null, null, 1, Now),
            SongCredit.Create(mergedSong.Id, person.Id, role.Id, null, null, 1, Now));
        await db.SaveChangesAsync();

        var store = new PersonCatalogReadStore(db);
        var publicResult = await store.GetDiscographyAsync(person.Id, false, 1, 20, CancellationToken.None);
        var adminResult = await store.GetDiscographyAsync(person.Id, true, 1, 20, CancellationToken.None);

        Assert.Equal(2, publicResult.TotalCount);
        Assert.Contains(publicResult.Items, x => x.Id == titleCreditOnly.Id);
        Assert.Contains(publicResult.Items, x => x.Id == songCreditTitle.Id);
        Assert.Equal(3, adminResult.TotalCount);
        Assert.DoesNotContain(adminResult.Items, x => x.Id == mergedSongTitle.Id);
        Assert.Single(publicResult.Items, x => x.Id == songCreditTitle.Id);
    }

    [Fact]
    public async Task Songbook_UsesOnlyExplicitSongCredits_PreservesRoles_AndShowsTitleAppearances()
    {
        await using var db = CreateContext();
        var artist = Artist.Create("Deep Purple", Now);
        artist.Publish(Now);
        var type = TitleType.Create("album", "Album", Now);
        var first = Title.Create(artist.Id, type.Id, "In Rock", Now);
        first.Publish(Now);
        var second = Title.Create(artist.Id, type.Id, "Deep Purple in Rock (Edition)", Now);
        second.Publish(Now);
        var person = Person.Create("Jon Lord", null, Now);
        person.Publish(Now);
        var producer = Role.Create("producer", RoleCategory.Production, null, 1, Now);
        var composer = Role.Create("composer", RoleCategory.Composition, null, 2, Now);
        var creditedSong = Song.Create("Child in Time", Now);
        creditedSong.Publish(Now);
        var titleOnlySong = Song.Create("Speed King", Now);
        titleOnlySong.Publish(Now);

        db.AddRange(artist, type, first, second, person, producer, composer, creditedSong, titleOnlySong);
        db.AddRange(
            TitleSong.Create(first.Id, creditedSong.Id, 1, Now),
            TitleSong.Create(second.Id, creditedSong.Id, 1, Now),
            TitleSong.Create(first.Id, titleOnlySong.Id, 2, Now),
            TitleCredit.Create(first.Id, person.Id, producer.Id, null, null, 1, Now),
            SongCredit.Create(creditedSong.Id, person.Id, composer.Id, null, "organ", 1, Now),
            SongCredit.Create(creditedSong.Id, person.Id, producer.Id, null, null, 2, Now));
        await db.SaveChangesAsync();

        var store = new PersonCatalogReadStore(db);
        var result = await store.GetSongbookAsync(person.Id, false, 1, 20, CancellationToken.None);

        var item = Assert.Single(result.Items);
        Assert.Equal(creditedSong.Id, item.Id);
        Assert.Equal(2, item.Roles.Count);
        Assert.Equal(2, item.AppearsOn.Count);
        Assert.DoesNotContain(result.Items, x => x.Id == titleOnlySong.Id);
    }

    [Fact]
    public async Task Handlers_HideUnpublishedPersonAndRejectInvalidPaging()
    {
        await using var db = CreateContext();
        var person = Person.Create("Draft Person", null, Now);
        db.Persons.Add(person);
        await db.SaveChangesAsync();
        var handlers = new PersonCatalogQueryHandlers(new PersonStore(db), new PersonCatalogReadStore(db));

        var hidden = await handlers.HandleAsync(
            new GetPersonDiscographyQuery(null, person.Id, 1, 20), CancellationToken.None);
        var invalidPage = await handlers.HandleAsync(
            new GetPersonSongbookQuery(null, person.Id, 0, 20), CancellationToken.None);

        Assert.Equal(Rockpedia.Application.Common.UseCaseStatus.NotFound, hidden.Status);
        Assert.Equal(Rockpedia.Application.Common.UseCaseStatus.ValidationFailed, invalidPage.Status);
    }
}
