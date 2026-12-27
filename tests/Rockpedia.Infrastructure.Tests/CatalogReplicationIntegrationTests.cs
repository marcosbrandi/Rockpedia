using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Artists;
using Rockpedia.Application.Common;
using Rockpedia.Application.LineUps;
using Rockpedia.Application.LineUpCatalog;
using Rockpedia.Application.Songs;
using Rockpedia.Application.Titles;
using Rockpedia.Application.TitleSongs;
using Rockpedia.Application.TitleTypes;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

/// <summary>
/// Replication of the Artist reference pattern to LineUp, Title, Song,
/// TitleSong and TitleType against the real EF stores and unit of work.
/// </summary>
public sealed class CatalogReplicationIntegrationTests
{
    private static readonly ActorContext Admin =
        ActorContext.Admin("admin-1", Guid.CreateVersion7());

    private static CatalogDbContext CreateContext() => new(
        new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.CreateVersion7().ToString())
            .Options);

    [Fact]
    public async Task FullCatalogFlow_PublishesAndListsWithVisibility()
    {
        await using var dbContext = CreateContext();
        await dbContext.Database.EnsureCreatedAsync();
        var unitOfWork = new CatalogUnitOfWork(dbContext);
        var artistCommands = new ArtistCommandHandlers(
            new ArtistStore(dbContext), unitOfWork, TimeProvider.System);
        var lineUpCommands = new LineUpCommandHandlers(
            new LineUpStore(dbContext), new ArtistStore(dbContext), unitOfWork, TimeProvider.System);
        var lineUpQueries = new LineUpQueryHandlers(new LineUpStore(dbContext));
        var titleCommands = new TitleCommandHandlers(
            new TitleStore(dbContext), new ArtistStore(dbContext),
            new TitleTypeStore(dbContext), new LineUpStore(dbContext), unitOfWork, TimeProvider.System);
        var titleQueries = new TitleQueryHandlers(new TitleStore(dbContext));
        var songCommands = new SongCommandHandlers(
            new SongStore(dbContext), unitOfWork, TimeProvider.System);
        var titleSongCommands = new TitleSongCommandHandlers(
            new TitleSongStore(dbContext), new TitleStore(dbContext),
            new SongStore(dbContext), unitOfWork, TimeProvider.System);
        var titleSongQueries = new TitleSongQueryHandlers(
            new TitleSongStore(dbContext), new TitleStore(dbContext));
        var titleTypeQueries = new TitleTypeQueryHandlers(new TitleTypeStore(dbContext));

        var artist = await artistCommands.HandleAsync(
            new CreateArtistCommand(Admin, "Black Sabbath"), CancellationToken.None);
        Assert.True(artist.IsSuccess);
        await artistCommands.HandleAsync(
            new PublishArtistCommand(Admin, artist.Value!.Id), CancellationToken.None);

        var lineUp = await lineUpCommands.HandleAsync(
            new CreateLineUpCommand(
                Admin, artist.Value.Id, Name: null,
                new PartialDateInput("1968"), new PartialDateInput("1979")),
            CancellationToken.None);
        Assert.True(lineUp.IsSuccess);
        Assert.Equal("1968 – 1979", lineUp.Value!.Name);
        Assert.False(lineUp.Value.HasChronologyWarning);

        var publicLineUpsBefore = await lineUpQueries.HandleAsync(
            new ListArtistLineUpsQuery(null, artist.Value.Id), CancellationToken.None);
        Assert.Empty(publicLineUpsBefore.Value!);
        await lineUpCommands.HandleAsync(
            new PublishLineUpCommand(Admin, lineUp.Value.Id), CancellationToken.None);
        var publicLineUpsAfter = await lineUpQueries.HandleAsync(
            new ListArtistLineUpsQuery(null, artist.Value.Id), CancellationToken.None);
        Assert.Single(publicLineUpsAfter.Value!);

        var titleTypes = await titleTypeQueries.HandleAsync(
            new ListTitleTypesQuery(null), CancellationToken.None);
        var albumType = titleTypes.Value!.Single(type => type.Code == "album");
        Assert.True(albumType.IsCollectionEligible);
        Assert.True(albumType.IsRatingEligible);
        var otherType = titleTypes.Value.Single(type => type.Code == "other");
        Assert.False(otherType.IsCollectionEligible);

        var title = await titleCommands.HandleAsync(
            new CreateTitleCommand(Admin, artist.Value.Id, albumType.Id, "Paranoid"),
            CancellationToken.None);
        Assert.True(title.IsSuccess);
        var publishedTitle = await titleCommands.HandleAsync(
            new PublishTitleCommand(Admin, title.Value!.Id), CancellationToken.None);
        Assert.True(publishedTitle.IsSuccess);

        var song = await songCommands.HandleAsync(
            new CreateSongCommand(Admin, "War Pigs"), CancellationToken.None);
        Assert.True(song.IsSuccess);
        await songCommands.HandleAsync(
            new PublishSongCommand(Admin, song.Value!.Id), CancellationToken.None);

        var titleSong = await titleSongCommands.HandleAsync(
            new AddTitleSongCommand(Admin, title.Value.Id, song.Value.Id, 1),
            CancellationToken.None);
        Assert.True(titleSong.IsSuccess);

        var publicTracks = await titleSongQueries.HandleAsync(
            new ListTitleSongsQuery(null, title.Value.Id), CancellationToken.None);
        Assert.Single(publicTracks.Value!);
        Assert.Equal(1, publicTracks.Value![0].DefaultPosition);
        Assert.Equal("War Pigs", publicTracks.Value![0].SongName);

        var draftSong = await songCommands.HandleAsync(
            new CreateSongCommand(Admin, "Draft Track Hidden From Visitors"), CancellationToken.None);
        Assert.True(draftSong.IsSuccess);
        var draftTrack = await titleSongCommands.HandleAsync(
            new AddTitleSongCommand(Admin, title.Value.Id, draftSong.Value!.Id, 2),
            CancellationToken.None);
        Assert.True(draftTrack.IsSuccess);

        publicTracks = await titleSongQueries.HandleAsync(
            new ListTitleSongsQuery(null, title.Value.Id), CancellationToken.None);
        Assert.Equal(2, publicTracks.Value!.Count);
        Assert.Null(publicTracks.Value.Single(item => item.SongId == draftSong.Value.Id).SongName);

        var adminTracks = await titleSongQueries.HandleAsync(
            new ListTitleSongsQuery(Admin, title.Value.Id), CancellationToken.None);
        Assert.Equal("Draft Track Hidden From Visitors",
            adminTracks.Value!.Single(item => item.SongId == draftSong.Value.Id).SongName);

        var publicTitles = await titleQueries.HandleAsync(
            new SearchTitlesQuery(null, "Paranoid", artist.Value.Id, 1, 10),
            CancellationToken.None);
        Assert.Equal(1, publicTitles.Value!.TotalCount);

        var auditEvents = await dbContext.AuditEvents.AsNoTracking()
            .OrderBy(auditEvent => auditEvent.Sequence).ToListAsync();
        Assert.All(auditEvents, auditEvent => Assert.True(auditEvent.HasValidRowHash()));
        Assert.Contains(auditEvents, auditEvent => auditEvent.EntityType == "LineUp");
        Assert.Contains(auditEvents, auditEvent => auditEvent.EntityType == "Title");
        Assert.Contains(auditEvents, auditEvent => auditEvent.EntityType == "Song");
        Assert.Contains(auditEvents, auditEvent => auditEvent.EntityType == "TitleSong");
    }

    [Fact]
    public async Task PublishTitle_WithUnpublishedArtist_RequiresConfirmation()
    {
        await using var dbContext = CreateContext();
        await dbContext.Database.EnsureCreatedAsync();
        var unitOfWork = new CatalogUnitOfWork(dbContext);
        var artistCommands = new ArtistCommandHandlers(
            new ArtistStore(dbContext), unitOfWork, TimeProvider.System);
        var titleCommands = new TitleCommandHandlers(
            new TitleStore(dbContext), new ArtistStore(dbContext),
            new TitleTypeStore(dbContext), new LineUpStore(dbContext), unitOfWork, TimeProvider.System);
        var titleTypeQueries = new TitleTypeQueryHandlers(new TitleTypeStore(dbContext));

        var artist = await artistCommands.HandleAsync(
            new CreateArtistCommand(Admin, "Draft Band"), CancellationToken.None);
        var albumType = (await titleTypeQueries.HandleAsync(
            new ListTitleTypesQuery(Admin), CancellationToken.None))
            .Value!.Single(type => type.Code == "album");
        var title = await titleCommands.HandleAsync(
            new CreateTitleCommand(Admin, artist.Value!.Id, albumType.Id, "Draft Album"),
            CancellationToken.None);

        var unconfirmed = await titleCommands.HandleAsync(
            new PublishTitleCommand(Admin, title.Value!.Id), CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, unconfirmed.Status);

        var confirmed = await titleCommands.HandleAsync(
            new PublishTitleCommand(Admin, title.Value.Id, ConfirmUnpublishedArtist: true),
            CancellationToken.None);
        Assert.True(confirmed.IsSuccess);
        Assert.Equal("published", confirmed.Value!.Status);
    }

    [Fact]
    public async Task LineUpChronologyWarning_DoesNotBlockSaving()
    {
        await using var dbContext = CreateContext();
        await dbContext.Database.EnsureCreatedAsync();
        var unitOfWork = new CatalogUnitOfWork(dbContext);
        var artistCommands = new ArtistCommandHandlers(
            new ArtistStore(dbContext), unitOfWork, TimeProvider.System);
        var lineUpCommands = new LineUpCommandHandlers(
            new LineUpStore(dbContext), new ArtistStore(dbContext), unitOfWork, TimeProvider.System);

        var artist = await artistCommands.HandleAsync(
            new CreateArtistCommand(Admin, "Time Band"), CancellationToken.None);
        var lineUp = await lineUpCommands.HandleAsync(
            new CreateLineUpCommand(
                Admin, artist.Value!.Id, "Reversed",
                new PartialDateInput("1980"), new PartialDateInput("1970")),
            CancellationToken.None);

        Assert.True(lineUp.IsSuccess);
        Assert.True(lineUp.Value!.HasChronologyWarning);
    }

    [Fact]
    public async Task SetTitleLineUp_RequiresSameArtistAndCanBeCleared()
    {
        await using var dbContext = CreateContext();
        await dbContext.Database.EnsureCreatedAsync();
        var unitOfWork = new CatalogUnitOfWork(dbContext);
        var artistCommands = new ArtistCommandHandlers(
            new ArtistStore(dbContext), unitOfWork, TimeProvider.System);
        var lineUpCommands = new LineUpCommandHandlers(
            new LineUpStore(dbContext), new ArtistStore(dbContext), unitOfWork, TimeProvider.System);
        var titleTypeQueries = new TitleTypeQueryHandlers(new TitleTypeStore(dbContext));
        var titleCommands = new TitleCommandHandlers(
            new TitleStore(dbContext), new ArtistStore(dbContext),
            new TitleTypeStore(dbContext), new LineUpStore(dbContext), unitOfWork, TimeProvider.System);

        var artist = await artistCommands.HandleAsync(
            new CreateArtistCommand(Admin, "Association Band"), CancellationToken.None);
        var otherArtist = await artistCommands.HandleAsync(
            new CreateArtistCommand(Admin, "Other Band"), CancellationToken.None);
        var albumType = (await titleTypeQueries.HandleAsync(
            new ListTitleTypesQuery(Admin), CancellationToken.None))
            .Value!.Single(type => type.Code == "album");
        var title = await titleCommands.HandleAsync(
            new CreateTitleCommand(Admin, artist.Value!.Id, albumType.Id, "Association Album"),
            CancellationToken.None);
        var lineUp = await lineUpCommands.HandleAsync(
            new CreateLineUpCommand(
                Admin, artist.Value.Id, "Classic",
                new PartialDateInput("1970"), new PartialDateInput("1975")),
            CancellationToken.None);
        var foreignLineUp = await lineUpCommands.HandleAsync(
            new CreateLineUpCommand(
                Admin, otherArtist.Value!.Id, "Foreign",
                new PartialDateInput("1970"), new PartialDateInput("1975")),
            CancellationToken.None);

        var rejected = await titleCommands.HandleAsync(
            new SetTitleLineUpCommand(Admin, title.Value!.Id, foreignLineUp.Value!.Id),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, rejected.Status);

        var assigned = await titleCommands.HandleAsync(
            new SetTitleLineUpCommand(Admin, title.Value.Id, lineUp.Value!.Id),
            CancellationToken.None);
        Assert.True(assigned.IsSuccess);
        Assert.Equal(lineUp.Value.Id, assigned.Value!.LineUpId);

        var cleared = await titleCommands.HandleAsync(
            new SetTitleLineUpCommand(Admin, title.Value.Id, null),
            CancellationToken.None);
        Assert.True(cleared.IsSuccess);
        Assert.Null(cleared.Value!.LineUpId);

        var auditEvents = await dbContext.AuditEvents.AsNoTracking()
            .Where(auditEvent => auditEvent.EntityType == "Title")
            .OrderBy(auditEvent => auditEvent.Sequence)
            .ToListAsync();
        Assert.Contains(auditEvents, auditEvent =>
            auditEvent.Operation == "set_line_up" && (auditEvent.AfterJson ?? string.Empty).Contains(lineUp.Value.Id.ToString()));
        Assert.Contains(auditEvents, auditEvent =>
            auditEvent.Operation == "set_line_up" && (auditEvent.AfterJson ?? string.Empty).Contains("lineUpId") && (auditEvent.AfterJson ?? string.Empty).Contains("null"));
    }


    [Fact]
    public async Task LineUpDiscographyAndSongbook_UseExplicitAssociationAndDeduplicateSongs()
    {
        await using var dbContext = CreateContext();
        await dbContext.Database.EnsureCreatedAsync();
        var unitOfWork = new CatalogUnitOfWork(dbContext);
        var artistStore = new ArtistStore(dbContext);
        var lineUpStore = new LineUpStore(dbContext);
        var artistCommands = new ArtistCommandHandlers(artistStore, unitOfWork, TimeProvider.System);
        var lineUpCommands = new LineUpCommandHandlers(
            lineUpStore, artistStore, unitOfWork, TimeProvider.System);
        var titleTypeQueries = new TitleTypeQueryHandlers(new TitleTypeStore(dbContext));
        var titleCommands = new TitleCommandHandlers(
            new TitleStore(dbContext), artistStore, new TitleTypeStore(dbContext),
            lineUpStore, unitOfWork, TimeProvider.System);
        var songCommands = new SongCommandHandlers(
            new SongStore(dbContext), unitOfWork, TimeProvider.System);
        var titleSongCommands = new TitleSongCommandHandlers(
            new TitleSongStore(dbContext), new TitleStore(dbContext),
            new SongStore(dbContext), unitOfWork, TimeProvider.System);
        var queries = new LineUpCatalogQueryHandlers(
            lineUpStore, new LineUpCatalogReadStore(dbContext));

        var artist = await artistCommands.HandleAsync(
            new CreateArtistCommand(Admin, "Line-up Catalog Band"), CancellationToken.None);
        await artistCommands.HandleAsync(
            new PublishArtistCommand(Admin, artist.Value!.Id), CancellationToken.None);
        var lineUp = await lineUpCommands.HandleAsync(
            new CreateLineUpCommand(Admin, artist.Value.Id, "Classic",
                new PartialDateInput("1970"), new PartialDateInput("1975")),
            CancellationToken.None);
        await lineUpCommands.HandleAsync(
            new PublishLineUpCommand(Admin, lineUp.Value!.Id), CancellationToken.None);

        var albumType = (await titleTypeQueries.HandleAsync(
            new ListTitleTypesQuery(Admin), CancellationToken.None))
            .Value!.Single(type => type.Code == "album");
        var firstTitle = await titleCommands.HandleAsync(
            new CreateTitleCommand(Admin, artist.Value.Id, albumType.Id, "First Album"),
            CancellationToken.None);
        var secondTitle = await titleCommands.HandleAsync(
            new CreateTitleCommand(Admin, artist.Value.Id, albumType.Id, "Second Album"),
            CancellationToken.None);
        foreach (var titleId in new[] { firstTitle.Value!.Id, secondTitle.Value!.Id })
        {
            var assigned = await titleCommands.HandleAsync(
                new SetTitleLineUpCommand(Admin, titleId, lineUp.Value.Id), CancellationToken.None);
            Assert.True(assigned.IsSuccess);
            await titleCommands.HandleAsync(
                new PublishTitleCommand(Admin, titleId), CancellationToken.None);
        }

        var song = await songCommands.HandleAsync(
            new CreateSongCommand(Admin, "Shared Song"), CancellationToken.None);
        await songCommands.HandleAsync(
            new PublishSongCommand(Admin, song.Value!.Id), CancellationToken.None);
        await titleSongCommands.HandleAsync(
            new AddTitleSongCommand(Admin, firstTitle.Value.Id, song.Value.Id, 1), CancellationToken.None);
        await titleSongCommands.HandleAsync(
            new AddTitleSongCommand(Admin, secondTitle.Value.Id, song.Value.Id, 1), CancellationToken.None);

        var discography = await queries.HandleAsync(
            new GetLineUpDiscographyQuery(null, lineUp.Value.Id, 1, 1), CancellationToken.None);
        Assert.True(discography.IsSuccess);
        Assert.Equal(2, discography.Value!.TotalCount);
        Assert.Single(discography.Value.Items);

        var songbook = await queries.HandleAsync(
            new GetLineUpSongbookQuery(null, lineUp.Value.Id, 1, 10), CancellationToken.None);
        Assert.True(songbook.IsSuccess);
        Assert.Equal(1, songbook.Value!.TotalCount);
        var item = Assert.Single(songbook.Value.Items);
        Assert.Equal("Shared Song", item.Name);
        Assert.Equal(2, item.AppearsOn.Count);
    }

}
