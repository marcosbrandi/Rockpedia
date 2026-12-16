using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Artists;
using Rockpedia.Application.LineUps;
using Rockpedia.Application.Common;
using Rockpedia.Application.Persons;
using Rockpedia.Application.Releases;
using Rockpedia.Application.Roles;
using Rockpedia.Application.Songs;
using Rockpedia.Application.Titles;
using Rockpedia.Application.TitleTypes;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

/// <summary>
/// Release/Recording slice against the real EF stores: default-version
/// invariant (P1-B), at-least-one-Artist publication rules (Q11), track
/// position uniqueness per medium, Title-in-Release validation, bonus
/// tracks as Track-only rows, and public visibility.
/// </summary>
public sealed class ReleaseRecordingIntegrationTests
{
    private static readonly ActorContext Admin =
        ActorContext.Admin("admin-1", Guid.CreateVersion7());

    private static CatalogDbContext CreateContext() => new(
        new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.CreateVersion7().ToString())
            .Options);

    [Fact]
    public async Task RecordingAndRelease_FullFlowWithInvariants()
    {
        await using var dbContext = CreateContext();
        await dbContext.Database.EnsureCreatedAsync();
        var unitOfWork = new CatalogUnitOfWork(dbContext);
        var artistCommands = new ArtistCommandHandlers(
            new ArtistStore(dbContext), unitOfWork, TimeProvider.System);
        var songCommands = new SongCommandHandlers(
            new SongStore(dbContext), unitOfWork, TimeProvider.System);
        var titleCommands = new TitleCommandHandlers(
            new TitleStore(dbContext), new ArtistStore(dbContext),
            new TitleTypeStore(dbContext), new LineUpStore(dbContext), unitOfWork, TimeProvider.System);
        var titleTypeQueries = new TitleTypeQueryHandlers(new TitleTypeStore(dbContext));
        var personCommands = new PersonCommandHandlers(
            new PersonStore(dbContext), new ArtistStore(dbContext),
            unitOfWork, TimeProvider.System);
        var roleQueries = new RoleQueryHandlers(new RoleStore(dbContext));
        var recordingCommands = new RecordingCommandHandlers(
            new RecordingStore(dbContext), new SongStore(dbContext),
            new ArtistStore(dbContext), new PersonStore(dbContext),
            new RoleStore(dbContext), unitOfWork, TimeProvider.System);
        var recordingQueries = new RecordingQueryHandlers(
            new RecordingStore(dbContext), new SongStore(dbContext),
            new ArtistStore(dbContext), new PersonStore(dbContext),
            new RoleStore(dbContext));
        var releaseCommands = new ReleaseCommandHandlers(
            new ReleaseStore(dbContext), new RecordingStore(dbContext),
            new TitleStore(dbContext), new ArtistStore(dbContext),
            unitOfWork, TimeProvider.System);
        var releaseQueries = new ReleaseQueryHandlers(
            new ReleaseStore(dbContext), new RecordingStore(dbContext),
            new TitleStore(dbContext), new ArtistStore(dbContext));

        var artist = await artistCommands.HandleAsync(
            new CreateArtistCommand(Admin, "Black Sabbath"), CancellationToken.None);
        await artistCommands.HandleAsync(
            new PublishArtistCommand(Admin, artist.Value!.Id), CancellationToken.None);
        var song = await songCommands.HandleAsync(
            new CreateSongCommand(Admin, "War Pigs"), CancellationToken.None);
        await songCommands.HandleAsync(
            new PublishSongCommand(Admin, song.Value!.Id), CancellationToken.None);
        var bonusSong = await songCommands.HandleAsync(
            new CreateSongCommand(Admin, "Walpurgis"), CancellationToken.None);
        await songCommands.HandleAsync(
            new PublishSongCommand(Admin, bonusSong.Value!.Id), CancellationToken.None);
        var titleTypes = await titleTypeQueries.HandleAsync(
            new ListTitleTypesQuery(null), CancellationToken.None);
        var album = titleTypes.Value!.Single(type => type.Code == "album");
        var title = await titleCommands.HandleAsync(
            new CreateTitleCommand(Admin, artist.Value.Id, album.Id, "Paranoid"),
            CancellationToken.None);
        await titleCommands.HandleAsync(
            new PublishTitleCommand(Admin, title.Value!.Id), CancellationToken.None);
        var otherTitle = await titleCommands.HandleAsync(
            new CreateTitleCommand(Admin, artist.Value.Id, album.Id, "Master of Reality"),
            CancellationToken.None);
        await titleCommands.HandleAsync(
            new PublishTitleCommand(Admin, otherTitle.Value!.Id), CancellationToken.None);

        // Recording without artists: Draft is fine, publication is not (Q11).
        var recording = await recordingCommands.HandleAsync(
            new CreateRecordingCommand(Admin, song.Value.Id, null),
            CancellationToken.None);
        Assert.True(recording.IsSuccess);
        var publishBlocked = await recordingCommands.HandleAsync(
            new PublishRecordingCommand(Admin, recording.Value!.Id),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, publishBlocked.Status);

        // The default version exists from creation (P1-B).
        var versions = await recordingQueries.HandleAsync(
            new ListRecordingVersionsQuery(Admin, recording.Value.Id),
            CancellationToken.None);
        var defaultVersion = Assert.Single(versions.Value!);
        Assert.True(defaultVersion.IsDefault);
        Assert.Equal("original", defaultVersion.Kind);

        // The default cannot be deleted; swapping the default is atomic.
        var deleteDefault = await recordingCommands.HandleAsync(
            new SoftDeleteRecordingVersionCommand(Admin, defaultVersion.Id),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, deleteDefault.Status);
        var remaster = await recordingCommands.HandleAsync(
            new AddRecordingVersionCommand(
                Admin, recording.Value.Id, "2012 remaster", "remaster"),
            CancellationToken.None);
        Assert.True(remaster.IsSuccess);
        Assert.False(remaster.Value!.IsDefault);
        await recordingCommands.HandleAsync(
            new SetDefaultRecordingVersionCommand(Admin, remaster.Value.Id),
            CancellationToken.None);
        versions = await recordingQueries.HandleAsync(
            new ListRecordingVersionsQuery(Admin, recording.Value.Id),
            CancellationToken.None);
        Assert.Equal(2, versions.Value!.Count);
        Assert.Single(versions.Value, version => version.IsDefault);
        Assert.Equal(
            remaster.Value.Id,
            versions.Value.Single(version => version.IsDefault).Id);

        // Artist association unblocks publication; the last Artist of a
        // published Recording cannot be removed.
        await recordingCommands.HandleAsync(
            new AddRecordingArtistCommand(Admin, recording.Value.Id, artist.Value.Id),
            CancellationToken.None);
        var published = await recordingCommands.HandleAsync(
            new PublishRecordingCommand(Admin, recording.Value.Id),
            CancellationToken.None);
        Assert.True(published.IsSuccess);
        var removeLastArtist = await recordingCommands.HandleAsync(
            new RemoveRecordingArtistCommand(
                Admin, recording.Value.Id, artist.Value.Id),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, removeLastArtist.Status);

        // Recording credit in the recording_credit context only.
        var person = await personCommands.HandleAsync(
            new CreatePersonCommand(Admin, "John Michael Osbourne"),
            CancellationToken.None);
        await personCommands.HandleAsync(
            new PublishPersonCommand(Admin, person.Value!.Id), CancellationToken.None);
        var roles = await roleQueries.HandleAsync(
            new ListRolesQuery(null), CancellationToken.None);
        var leadVocals = roles.Value!.Single(
            role => role.CanonicalName == "lead vocals");
        var credit = await recordingCommands.HandleAsync(
            new AddRecordingCreditCommand(
                Admin, recording.Value.Id, person.Value.Id, leadVocals.Id,
                "Ozzy", null, 1),
            CancellationToken.None);
        Assert.True(credit.IsSuccess);
        var publicCredits = await recordingQueries.HandleAsync(
            new ListRecordingCreditsQuery(null, recording.Value.Id),
            CancellationToken.None);
        Assert.Single(publicCredits.Value!);

        // Bonus-track recording of a Song with no TitleSong membership.
        var bonusRecording = await recordingCommands.HandleAsync(
            new CreateRecordingCommand(
                Admin, bonusSong.Value.Id, null, [artist.Value.Id]),
            CancellationToken.None);
        await recordingCommands.HandleAsync(
            new PublishRecordingCommand(Admin, bonusRecording.Value!.Id),
            CancellationToken.None);
        var bonusVersions = await recordingQueries.HandleAsync(
            new ListRecordingVersionsQuery(Admin, bonusRecording.Value.Id),
            CancellationToken.None);
        var bonusVersion = Assert.Single(bonusVersions.Value!);

        // Release with one Title; formats are seeded.
        var formats = await releaseQueries.HandleAsync(
            new ListReleaseFormatsQuery(null), CancellationToken.None);
        Assert.Equal(6, formats.Value!.Count);
        var lp = formats.Value.Single(format => format.Code == "lp");
        var release = await releaseCommands.HandleAsync(
            new CreateReleaseCommand(
                Admin, "Original UK pressing", new PartialDateInput("1970"),
                "gb", [title.Value.Id]),
            CancellationToken.None);
        Assert.True(release.IsSuccess);
        Assert.Equal("GB", release.Value!.CountryCode);
        var medium = await releaseCommands.HandleAsync(
            new AddReleaseMediumCommand(Admin, release.Value.Id, lp.Id, 1, "LP 1"),
            CancellationToken.None);
        Assert.True(medium.IsSuccess);
        var duplicateMediumPosition = await releaseCommands.HandleAsync(
            new AddReleaseMediumCommand(Admin, release.Value.Id, lp.Id, 1),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, duplicateMediumPosition.Status);

        // Track Title must belong to the Release (composite FK rule).
        var wrongTitleTrack = await releaseCommands.HandleAsync(
            new AddTrackCommand(
                Admin, medium.Value!.Id, otherTitle.Value.Id, remaster.Value.Id, 1,
                [artist.Value.Id]),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, wrongTitleTrack.Status);

        // Track without artists blocks Release publication (Q11).
        var track = await releaseCommands.HandleAsync(
            new AddTrackCommand(
                Admin, medium.Value.Id, title.Value.Id, remaster.Value.Id, 1),
            CancellationToken.None);
        Assert.True(track.IsSuccess);
        var releasePublishBlocked = await releaseCommands.HandleAsync(
            new PublishReleaseCommand(Admin, release.Value.Id),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, releasePublishBlocked.Status);

        // Position is unique within the medium only.
        var duplicatePosition = await releaseCommands.HandleAsync(
            new AddTrackCommand(
                Admin, medium.Value.Id, title.Value.Id, bonusVersion.Id, 1,
                [artist.Value.Id]),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, duplicatePosition.Status);

        // Bonus track: Track-only row, no TitleSong required (Q5).
        var bonusTrack = await releaseCommands.HandleAsync(
            new AddTrackCommand(
                Admin, medium.Value.Id, title.Value.Id, bonusVersion.Id, 2,
                [artist.Value.Id]),
            CancellationToken.None);
        Assert.True(bonusTrack.IsSuccess);

        await releaseCommands.HandleAsync(
            new AddTrackArtistCommand(Admin, track.Value!.Id, artist.Value.Id),
            CancellationToken.None);
        var releasePublished = await releaseCommands.HandleAsync(
            new PublishReleaseCommand(Admin, release.Value.Id),
            CancellationToken.None);
        Assert.True(releasePublished.IsSuccess);

        // Public tracklist shows both tracks with their artists.
        var publicTracks = await releaseQueries.HandleAsync(
            new ListTracksQuery(null, medium.Value.Id), CancellationToken.None);
        Assert.Equal(2, publicTracks.Value!.Count);
        Assert.Equal(1, publicTracks.Value[0].Position);
        Assert.Single(publicTracks.Value[0].Artists);
        Assert.Equal(bonusSong.Value.Id, publicTracks.Value[1].SongId);

        // Removing the Title association is blocked while Tracks use it.
        var removeTitle = await releaseCommands.HandleAsync(
            new RemoveReleaseTitleCommand(Admin, release.Value.Id, title.Value.Id),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, removeTitle.Status);

        // Public search finds the published Release.
        var search = await releaseQueries.HandleAsync(
            new SearchReleasesQuery(null, "uk pressing", 1, 10),
            CancellationToken.None);
        Assert.Equal(1, search.Value!.TotalCount);
    }

    [Fact]
    public async Task Release_WithoutTitles_CannotPublish()
    {
        await using var dbContext = CreateContext();
        await dbContext.Database.EnsureCreatedAsync();
        var unitOfWork = new CatalogUnitOfWork(dbContext);
        var releaseCommands = new ReleaseCommandHandlers(
            new ReleaseStore(dbContext), new RecordingStore(dbContext),
            new TitleStore(dbContext), new ArtistStore(dbContext),
            unitOfWork, TimeProvider.System);

        var release = await releaseCommands.HandleAsync(
            new CreateReleaseCommand(Admin, null, null, null), CancellationToken.None);
        Assert.True(release.IsSuccess);

        var publish = await releaseCommands.HandleAsync(
            new PublishReleaseCommand(Admin, release.Value!.Id),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, publish.Status);
    }
}
