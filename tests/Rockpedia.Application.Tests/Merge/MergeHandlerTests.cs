using Rockpedia.Application.Artists;
using Rockpedia.Application.Common;
using Rockpedia.Application.Merge;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Community;

namespace Rockpedia.Application.Tests.Merge;

public sealed class MergeHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 13, 8, 0, 0, TimeSpan.Zero);

    private readonly FakeMergeStore _store = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly MergeCommandHandlers _handlers;
    private readonly ActorContext _admin =
        ActorContext.Admin("admin-1", Guid.CreateVersion7());
    private readonly ActorContext _visitor =
        ActorContext.Visitor(Guid.CreateVersion7());

    public MergeHandlerTests()
    {
        _handlers = new MergeCommandHandlers(
            _store, _unitOfWork, new FixedTimeProvider(Now));
    }

    private MergeWorkspace Workspace => _store.Workspace;

    private Task<UseCaseResult<MergePreviewResult>> PreviewAsync(
        string type, Guid survivorId, Guid loserId, ActorContext? actor = null) =>
        _handlers.HandleAsync(
            new PreviewMergeCommand(actor ?? _admin, type, survivorId, loserId),
            CancellationToken.None);

    private Task<UseCaseResult<MergeResult>> ExecuteAsync(
        string type, Guid survivorId, Guid loserId, ActorContext? actor = null) =>
        _handlers.HandleAsync(
            new ExecuteMergeCommand(actor ?? _admin, type, survivorId, loserId),
            CancellationToken.None);

    [Fact]
    public async Task ArtistMerge_RepointsAndDeduplicatesEverything()
    {
        var survivor = Artist.Create("The Band", Now);
        var loser = Artist.Create("The Band (duplicate)", Now);
        survivor.Publish(Now);
        loser.Publish(Now);
        Workspace.Artists.AddRange([survivor, loser]);

        var titleTypeId = Guid.CreateVersion7();
        var title = Title.Create(loser.Id, titleTypeId, "Album", Now);
        Workspace.Titles.Add(title);

        var survivorLineUp = LineUp.Create(survivor.Id, "Classic", null, null, Now);
        survivorLineUp.SetDifferentiator("1970", Now);
        var loserLineUp = LineUp.Create(loser.Id, "Classic", null, null, Now);
        loserLineUp.SetDifferentiator("1970", Now);
        var otherLineUp = LineUp.Create(loser.Id, "Reunion", null, null, Now);
        Workspace.LineUps.AddRange([survivorLineUp, loserLineUp, otherLineUp]);

        var person = Person.Create("Singer One", null, Now);
        var otherPerson = Person.Create("Drummer Two", null, Now);
        Workspace.Persons.AddRange([person, otherPerson]);
        var keptMember = LineUpMember.Create(
            survivorLineUp.Id, person.Id, null, null, Now);
        var duplicateMember = LineUpMember.Create(
            loserLineUp.Id, person.Id, null, null, Now);
        var movedMember = LineUpMember.Create(
            loserLineUp.Id, otherPerson.Id, null, null, Now);
        Workspace.LineUpMembers.AddRange(
            [keptMember, duplicateMember, movedMember]);
        var roleId = Guid.CreateVersion7();
        var otherRoleId = Guid.CreateVersion7();
        Workspace.LineUpMemberRoles.AddRange([
            LineUpMemberRole.Create(keptMember.Id, roleId, Now),
            LineUpMemberRole.Create(duplicateMember.Id, roleId, Now),
            LineUpMemberRole.Create(duplicateMember.Id, otherRoleId, Now),
        ]);
        var source = Source.Create("Book", SourceType.Book, null, 2000, null, Now);
        var evidence = Evidence.Create(
            source.Id, EvidenceTargetType.LineUpMember, duplicateMember.Id,
            null, "p. 1", Now);
        Workspace.Evidence.Add(evidence);

        Workspace.ArtistAliases.AddRange([
            ArtistAlias.Create(
                survivor.Id, "TB", ArtistAliasType.Abbreviation,
                null, null, null, null, Now),
            ArtistAlias.Create(
                loser.Id, "TB", ArtistAliasType.Abbreviation,
                null, null, null, null, Now),
            ArtistAlias.Create(
                loser.Id, "The Band", ArtistAliasType.AlternateBilling,
                null, null, null, null, Now),
        ]);

        var recordingId = Guid.CreateVersion7();
        Workspace.RecordingArtists.AddRange([
            RecordingArtist.Create(recordingId, survivor.Id, 1, Now),
            RecordingArtist.Create(recordingId, loser.Id, 2, Now),
            RecordingArtist.Create(Guid.CreateVersion7(), loser.Id, 1, Now),
        ]);
        var trackId = Guid.CreateVersion7();
        Workspace.TrackArtists.AddRange([
            TrackArtist.Create(trackId, survivor.Id, 1, Now),
            TrackArtist.Create(trackId, loser.Id, 2, Now),
        ]);
        Workspace.Comments.Add(Comment.Create(
            Guid.CreateVersion7(), CommentTargetType.Artist, loser.Id,
            "Great band", Now));
        Workspace.CatalogImages.AddRange([
            CatalogImage.Create(
                ImageOwnerType.Artist, survivor.Id, "a".PadRight(64, 'a') + ".jpg",
                "image/jpeg", 10, 1, 1, null, "admin", Now),
            CatalogImage.Create(
                ImageOwnerType.Artist, loser.Id, "b".PadRight(64, 'b') + ".jpg",
                "image/jpeg", 10, 1, 1, null, "admin", Now),
        ]);
        var earlierDuplicate = Artist.Create("The Band (old duplicate)", Now);
        earlierDuplicate.MarkMergedInto(loser.Id, Now);
        Workspace.Artists.Add(earlierDuplicate);

        var preview = await PreviewAsync("artist", survivor.Id, loser.Id);
        Assert.True(preview.IsSuccess);
        Assert.True(preview.Value!.CanMerge);
        Assert.Contains(preview.Value.Relations,
            relation => relation.Relation == "titles" && relation.Repointed == 1);
        Assert.Contains(preview.Value.Relations,
            relation => relation.Relation == "line_ups" &&
                        relation.Repointed == 1 && relation.Deduplicated == 1);
        Assert.Contains(preview.Value.Conflicts,
            conflict => conflict.Contains("primary image"));

        var forbidden = await ExecuteAsync(
            "artist", survivor.Id, loser.Id, _visitor);
        Assert.Equal(UseCaseStatus.Forbidden, forbidden.Status);

        var result = await ExecuteAsync("artist", survivor.Id, loser.Id);
        Assert.True(result.IsSuccess);
        Assert.True(loser.IsDeleted);
        Assert.Equal(survivor.Id, loser.MergedIntoId);
        Assert.Equal(survivor.Id, earlierDuplicate.MergedIntoId);
        Assert.Equal(survivor.Id, title.ArtistId);
        Assert.True(loserLineUp.IsDeleted);
        Assert.Equal(survivor.Id, otherLineUp.ArtistId);
        Assert.True(duplicateMember.IsDeleted);
        Assert.Equal(survivorLineUp.Id, movedMember.LineUpId);
        Assert.Equal(keptMember.Id, evidence.LineUpMemberId);
        Assert.Equal(2, Workspace.LineUpMemberRoles.Count(
            role => role.LineUpMemberId == keptMember.Id && !role.IsDeleted));
        Assert.Equal(2, Workspace.RecordingArtists.Count);
        Assert.All(Workspace.RecordingArtists,
            join => Assert.Equal(survivor.Id, join.ArtistId));
        Assert.Single(Workspace.TrackArtists);
        Assert.Equal(survivor.Id, Workspace.Comments[0].ArtistId);
        Assert.Equal(2, Workspace.CatalogImages.Count(
            image => !image.IsDeleted && image.ArtistId == survivor.Id));
        Assert.Single(Workspace.CatalogImages,
            image => !image.IsDeleted && image.IsPrimary);
        Assert.Single(Workspace.ArtistAliases, alias => !alias.IsDeleted);
        Assert.Contains(_unitOfWork.Committed,
            entry => entry.EntityType == "Artist" &&
                     entry.Operation == "merge" &&
                     entry.AfterJson!.Contains("line_ups"));
        Assert.Throws<Domain.Common.DomainException>(() => loser.Restore(Now));
    }

    [Fact]
    public async Task ArtistMerge_BlockedWhenBothLinkedToPersons()
    {
        var survivor = Artist.Create("Solo", Now);
        var loser = Artist.Create("Solo duplicate", Now);
        Workspace.Artists.AddRange([survivor, loser]);
        Workspace.Persons.AddRange([
            Person.Create("Person One", survivor.Id, Now),
            Person.Create("Person Two", loser.Id, Now),
        ]);

        var preview = await PreviewAsync("artist", survivor.Id, loser.Id);
        Assert.True(preview.IsSuccess);
        Assert.False(preview.Value!.CanMerge);
        Assert.NotEmpty(preview.Value.Blockers);

        var result = await ExecuteAsync("artist", survivor.Id, loser.Id);
        Assert.Equal(UseCaseStatus.Conflict, result.Status);
        Assert.False(loser.IsDeleted);
        Assert.Contains(_unitOfWork.Failed,
            entry => entry.Operation == "merge");
    }

    [Fact]
    public async Task PersonMerge_DeduplicatesCreditsMembersAndDropsLoserLink()
    {
        var artist = Artist.Create("Solo Act", Now);
        Workspace.Artists.Add(artist);
        var survivor = Person.Create("Jane Doe", null, Now);
        var loser = Person.Create("Jane Doe (duplicate)", artist.Id, Now);
        Workspace.Persons.AddRange([survivor, loser]);

        var lineUpId = Guid.CreateVersion7();
        var keptMember = LineUpMember.Create(lineUpId, survivor.Id, null, null, Now);
        var duplicateMember = LineUpMember.Create(lineUpId, loser.Id, null, null, Now);
        Workspace.LineUpMembers.AddRange([keptMember, duplicateMember]);

        var titleId = Guid.CreateVersion7();
        var roleId = Guid.CreateVersion7();
        var keptCredit = TitleCredit.Create(
            titleId, survivor.Id, roleId, null, "lead", null, Now);
        var duplicateCredit = TitleCredit.Create(
            titleId, loser.Id, roleId, null, "lead", null, Now);
        var movedCredit = SongCredit.Create(
            Guid.CreateVersion7(), loser.Id, roleId, null, null, null, Now);
        Workspace.TitleCredits.AddRange([keptCredit, duplicateCredit]);
        Workspace.SongCredits.Add(movedCredit);
        var source = Source.Create("Book", SourceType.Book, null, null, null, Now);
        var evidence = Evidence.Create(
            source.Id, EvidenceTargetType.TitleCredit, duplicateCredit.Id,
            null, null, Now);
        Workspace.Evidence.Add(evidence);

        Workspace.PersonDefaultRoles.AddRange([
            PersonDefaultRole.Create(survivor.Id, roleId, null, Now),
            PersonDefaultRole.Create(loser.Id, roleId, null, Now),
        ]);
        Workspace.PersonAliases.Add(
            PersonAlias.Create(
                loser.Id, "Janie", PersonAliasType.StageName,
                null, null, null, null, Now));

        var result = await ExecuteAsync("person", survivor.Id, loser.Id);
        Assert.True(result.IsSuccess);
        Assert.Null(survivor.ArtistId);
        Assert.Null(loser.ArtistId);
        Assert.True(loser.IsDeleted);
        Assert.Equal(survivor.Id, loser.MergedIntoId);
        Assert.True(duplicateMember.IsDeleted);
        Assert.True(duplicateCredit.IsDeleted);
        Assert.Equal(keptCredit.Id, evidence.TitleCreditId);
        Assert.Equal(survivor.Id, movedCredit.PersonId);
        Assert.Single(Workspace.PersonDefaultRoles, role => !role.IsDeleted);
        Assert.Equal(survivor.Id, Workspace.PersonAliases[0].PersonId);
    }

    [Fact]
    public async Task PersonMerge_BlockedWhenLinkedToDifferentArtists()
    {
        var survivor = Person.Create("Jane Doe", Guid.CreateVersion7(), Now);
        var loser = Person.Create("Jane Doe", Guid.CreateVersion7(), Now);
        Workspace.Persons.AddRange([survivor, loser]);

        var preview = await PreviewAsync("person", survivor.Id, loser.Id);
        Assert.False(preview.Value!.CanMerge);
        var result = await ExecuteAsync("person", survivor.Id, loser.Id);
        Assert.Equal(UseCaseStatus.Conflict, result.Status);
        Assert.False(loser.IsDeleted);
    }

    [Fact]
    public async Task TitleMerge_DeduplicatesCommunityAndTracklist()
    {
        var artistId = Guid.CreateVersion7();
        var titleTypeId = Guid.CreateVersion7();
        var survivor = Title.Create(artistId, titleTypeId, "Album", Now);
        var loser = Title.Create(artistId, titleTypeId, "Album (duplicate)", Now);
        survivor.Publish(Now);
        loser.Publish(Now);
        Workspace.Titles.AddRange([survivor, loser]);

        var sharedSongId = Guid.CreateVersion7();
        var movedSongId = Guid.CreateVersion7();
        Workspace.TitleSongs.AddRange([
            TitleSong.Create(survivor.Id, sharedSongId, 1, Now),
            TitleSong.Create(loser.Id, sharedSongId, 1, Now),
            TitleSong.Create(loser.Id, movedSongId, 1, Now),
        ]);

        var userId = Guid.CreateVersion7();
        Workspace.TitleRatings.AddRange([
            TitleRating.Create(userId, survivor.Id, 5m, Now),
            TitleRating.Create(userId, loser.Id, 4m, Now),
            TitleRating.Create(Guid.CreateVersion7(), loser.Id, 3m, Now),
        ]);
        Workspace.CollectionItems.AddRange([
            CollectionItem.Create(
                userId, survivor.Id, CollectionItemStatus.Owned, null, Now),
            CollectionItem.Create(
                userId, loser.Id, CollectionItemStatus.Wishlist, null, Now),
        ]);

        var genreId = Guid.CreateVersion7();
        Workspace.TitleGenres.AddRange([
            TitleGenre.Create(survivor.Id, genreId, Now),
            TitleGenre.Create(loser.Id, genreId, Now),
        ]);

        var releaseId = Guid.CreateVersion7();
        var otherReleaseId = Guid.CreateVersion7();
        Workspace.ReleaseTitles.AddRange([
            ReleaseTitle.Create(releaseId, survivor.Id, 1, Now),
            ReleaseTitle.Create(releaseId, loser.Id, 1, Now),
            ReleaseTitle.Create(otherReleaseId, loser.Id, 1, Now),
        ]);
        var track = Track.Create(
            Guid.CreateVersion7(), releaseId, loser.Id,
            Guid.CreateVersion7(), 1, Now);
        var otherTrack = Track.Create(
            Guid.CreateVersion7(), otherReleaseId, loser.Id,
            Guid.CreateVersion7(), 1, Now);
        Workspace.Tracks.AddRange([track, otherTrack]);

        var preview = await PreviewAsync("title", survivor.Id, loser.Id);
        Assert.True(preview.Value!.CanMerge);
        Assert.Contains(preview.Value.Conflicts,
            conflict => conflict.Contains("rated both"));

        var result = await ExecuteAsync("title", survivor.Id, loser.Id);
        Assert.True(result.IsSuccess);
        Assert.Equal(survivor.Id, loser.MergedIntoId);
        var liveTitleSongs = Workspace.TitleSongs
            .Where(row => !row.IsDeleted).ToList();
        Assert.Equal(2, liveTitleSongs.Count);
        Assert.All(liveTitleSongs,
            row => Assert.Equal(survivor.Id, row.TitleId));
        Assert.Equal(
            [1, 2],
            liveTitleSongs.Select(row => row.DefaultPosition).Order().ToArray());
        Assert.Equal(2, Workspace.TitleRatings.Count(
            rating => !rating.IsDeleted));
        Assert.All(
            Workspace.TitleRatings.Where(rating => !rating.IsDeleted),
            rating => Assert.Equal(survivor.Id, rating.TitleId));
        Assert.Single(Workspace.CollectionItems, item => !item.IsDeleted);
        Assert.Single(Workspace.TitleGenres, row => !row.IsDeleted);
        Assert.Equal(2, Workspace.ReleaseTitles.Count);
        Assert.All(Workspace.ReleaseTitles,
            row => Assert.Equal(survivor.Id, row.TitleId));
        Assert.All(Workspace.Tracks,
            row => Assert.Equal(survivor.Id, row.TitleId));
    }

    [Fact]
    public async Task TitleMerge_BlockedForDifferentArtistOrType()
    {
        var survivor = Title.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(), "Album", Now);
        var loser = Title.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(), "Album", Now);
        Workspace.Titles.AddRange([survivor, loser]);

        var preview = await PreviewAsync("title", survivor.Id, loser.Id);
        Assert.False(preview.Value!.CanMerge);
        Assert.Equal(2, preview.Value.Blockers.Count);
    }

    [Fact]
    public async Task SongMerge_RepointsRecordingsAndDeduplicates()
    {
        var survivor = Song.Create("Song", Now);
        var loser = Song.Create("Song (duplicate)", Now);
        Workspace.Songs.AddRange([survivor, loser]);

        var ratingUserId = Guid.CreateVersion7();
        var secondRatingUserId = Guid.CreateVersion7();
        Workspace.SongRatings.AddRange([
            SongRating.Create(ratingUserId, survivor.Id, 5m, Now),
            SongRating.Create(ratingUserId, loser.Id, 4m, Now),
            SongRating.Create(secondRatingUserId, loser.Id, 3m, Now),
        ]);

        var titleId = Guid.CreateVersion7();
        Workspace.TitleSongs.AddRange([
            TitleSong.Create(titleId, survivor.Id, 1, Now),
            TitleSong.Create(titleId, loser.Id, 2, Now),
            TitleSong.Create(Guid.CreateVersion7(), loser.Id, 1, Now),
        ]);
        var recording = Recording.Create(loser.Id, null, Now);
        Workspace.Recordings.Add(recording);
        var genreId = Guid.CreateVersion7();
        Workspace.SongGenres.AddRange([
            SongGenre.Create(survivor.Id, genreId, Now),
            SongGenre.Create(loser.Id, genreId, Now),
        ]);
        Workspace.Comments.Add(Comment.Create(
            Guid.CreateVersion7(), CommentTargetType.Song, loser.Id,
            "Classic", Now));

using Rockpedia.Application.Artists;
using Rockpedia.Application.Common;
using Rockpedia.Application.Merge;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Community;

namespace Rockpedia.Application.Tests.Merge;

public sealed class MergeHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 13, 8, 0, 0, TimeSpan.Zero);

    private readonly FakeMergeStore _store = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly MergeCommandHandlers _handlers;
    private readonly ActorContext _admin =
        ActorContext.Admin("admin-1", Guid.CreateVersion7());
    private readonly ActorContext _visitor =
        ActorContext.Visitor(Guid.CreateVersion7());

    public MergeHandlerTests()
    {
        _handlers = new MergeCommandHandlers(
            _store, _unitOfWork, new FixedTimeProvider(Now));
    }

    private MergeWorkspace Workspace => _store.Workspace;

    private Task<UseCaseResult<MergePreviewResult>> PreviewAsync(
        string type, Guid survivorId, Guid loserId, ActorContext? actor = null) =>
        _handlers.HandleAsync(
            new PreviewMergeCommand(actor ?? _admin, type, survivorId, loserId),
            CancellationToken.None);

    private Task<UseCaseResult<MergeResult>> ExecuteAsync(
        string type, Guid survivorId, Guid loserId, ActorContext? actor = null) =>
        _handlers.HandleAsync(
            new ExecuteMergeCommand(actor ?? _admin, type, survivorId, loserId),
            CancellationToken.None);

    [Fact]
    public async Task ArtistMerge_RepointsAndDeduplicatesEverything()
    {
        var survivor = Artist.Create("The Band", Now);
        var loser = Artist.Create("The Band (duplicate)", Now);
        survivor.Publish(Now);
        loser.Publish(Now);
        Workspace.Artists.AddRange([survivor, loser]);

        var titleTypeId = Guid.CreateVersion7();
        var title = Title.Create(loser.Id, titleTypeId, "Album", Now);
        Workspace.Titles.Add(title);

        var survivorLineUp = LineUp.Create(survivor.Id, "Classic", null, null, Now);
        survivorLineUp.SetDifferentiator("1970", Now);
        var loserLineUp = LineUp.Create(loser.Id, "Classic", null, null, Now);
        loserLineUp.SetDifferentiator("1970", Now);
        var otherLineUp = LineUp.Create(loser.Id, "Reunion", null, null, Now);
        Workspace.LineUps.AddRange([survivorLineUp, loserLineUp, otherLineUp]);

        var person = Person.Create("Singer One", null, Now);
        var otherPerson = Person.Create("Drummer Two", null, Now);
        Workspace.Persons.AddRange([person, otherPerson]);
        var keptMember = LineUpMember.Create(
            survivorLineUp.Id, person.Id, null, null, Now);
        var duplicateMember = LineUpMember.Create(
            loserLineUp.Id, person.Id, null, null, Now);
        var movedMember = LineUpMember.Create(
            loserLineUp.Id, otherPerson.Id, null, null, Now);
        Workspace.LineUpMembers.AddRange(
            [keptMember, duplicateMember, movedMember]);
        var roleId = Guid.CreateVersion7();
        var otherRoleId = Guid.CreateVersion7();
        Workspace.LineUpMemberRoles.AddRange([
            LineUpMemberRole.Create(keptMember.Id, roleId, Now),
            LineUpMemberRole.Create(duplicateMember.Id, roleId, Now),
            LineUpMemberRole.Create(duplicateMember.Id, otherRoleId, Now),
        ]);
        var source = Source.Create("Book", SourceType.Book, null, 2000, null, Now);
        var evidence = Evidence.Create(
            source.Id, EvidenceTargetType.LineUpMember, duplicateMember.Id,
            null, "p. 1", Now);
        Workspace.Evidence.Add(evidence);

        Workspace.ArtistAliases.AddRange([
            ArtistAlias.Create(
                survivor.Id, "TB", ArtistAliasType.Abbreviation,
                null, null, null, null, Now),
            ArtistAlias.Create(
                loser.Id, "TB", ArtistAliasType.Abbreviation,
                null, null, null, null, Now),
            ArtistAlias.Create(
                loser.Id, "The Band", ArtistAliasType.AlternateBilling,
                null, null, null, null, Now),
        ]);

        var recordingId = Guid.CreateVersion7();
        Workspace.RecordingArtists.AddRange([
            RecordingArtist.Create(recordingId, survivor.Id, 1, Now),
            RecordingArtist.Create(recordingId, loser.Id, 2, Now),
            RecordingArtist.Create(Guid.CreateVersion7(), loser.Id, 1, Now),
        ]);
        var trackId = Guid.CreateVersion7();
        Workspace.TrackArtists.AddRange([
            TrackArtist.Create(trackId, survivor.Id, 1, Now),
            TrackArtist.Create(trackId, loser.Id, 2, Now),
        ]);
        Workspace.Comments.Add(Comment.Create(
            Guid.CreateVersion7(), CommentTargetType.Artist, loser.Id,
            "Great band", Now));
        Workspace.CatalogImages.AddRange([
            CatalogImage.Create(
                ImageOwnerType.Artist, survivor.Id, "a".PadRight(64, 'a') + ".jpg",
                "image/jpeg", 10, 1, 1, null, "admin", Now),
            CatalogImage.Create(
                ImageOwnerType.Artist, loser.Id, "b".PadRight(64, 'b') + ".jpg",
                "image/jpeg", 10, 1, 1, null, "admin", Now),
        ]);
        var earlierDuplicate = Artist.Create("The Band (old duplicate)", Now);
        earlierDuplicate.MarkMergedInto(loser.Id, Now);
        Workspace.Artists.Add(earlierDuplicate);

        var preview = await PreviewAsync("artist", survivor.Id, loser.Id);
        Assert.True(preview.IsSuccess);
        Assert.True(preview.Value!.CanMerge);
        Assert.Contains(preview.Value.Relations,
            relation => relation.Relation == "titles" && relation.Repointed == 1);
        Assert.Contains(preview.Value.Relations,
            relation => relation.Relation == "line_ups" &&
                        relation.Repointed == 1 && relation.Deduplicated == 1);
        Assert.Contains(preview.Value.Conflicts,
            conflict => conflict.Contains("primary image"));

        var forbidden = await ExecuteAsync(
            "artist", survivor.Id, loser.Id, _visitor);
        Assert.Equal(UseCaseStatus.Forbidden, forbidden.Status);

        var result = await ExecuteAsync("artist", survivor.Id, loser.Id);
        Assert.True(result.IsSuccess);
        Assert.True(loser.IsDeleted);
        Assert.Equal(survivor.Id, loser.MergedIntoId);
        Assert.Equal(survivor.Id, earlierDuplicate.MergedIntoId);
        Assert.Equal(survivor.Id, title.ArtistId);
        Assert.True(loserLineUp.IsDeleted);
        Assert.Equal(survivor.Id, otherLineUp.ArtistId);
        Assert.True(duplicateMember.IsDeleted);
        Assert.Equal(survivorLineUp.Id, movedMember.LineUpId);
        Assert.Equal(keptMember.Id, evidence.LineUpMemberId);
        Assert.Equal(2, Workspace.LineUpMemberRoles.Count(
            role => role.LineUpMemberId == keptMember.Id && !role.IsDeleted));
        Assert.Equal(2, Workspace.RecordingArtists.Count);
        Assert.All(Workspace.RecordingArtists,
            join => Assert.Equal(survivor.Id, join.ArtistId));
        Assert.Single(Workspace.TrackArtists);
        Assert.Equal(survivor.Id, Workspace.Comments[0].ArtistId);
        Assert.Equal(2, Workspace.CatalogImages.Count(
            image => !image.IsDeleted && image.ArtistId == survivor.Id));
        Assert.Single(Workspace.CatalogImages,
            image => !image.IsDeleted && image.IsPrimary);
        Assert.Single(Workspace.ArtistAliases, alias => !alias.IsDeleted);
        Assert.Contains(_unitOfWork.Committed,
            entry => entry.EntityType == "Artist" &&
                     entry.Operation == "merge" &&
                     entry.AfterJson!.Contains("line_ups"));
        Assert.Throws<Domain.Common.DomainException>(() => loser.Restore(Now));
    }

    [Fact]
    public async Task ArtistMerge_BlockedWhenBothLinkedToPersons()
    {
        var survivor = Artist.Create("Solo", Now);
        var loser = Artist.Create("Solo duplicate", Now);
        Workspace.Artists.AddRange([survivor, loser]);
        Workspace.Persons.AddRange([
            Person.Create("Person One", survivor.Id, Now),
            Person.Create("Person Two", loser.Id, Now),
        ]);

        var preview = await PreviewAsync("artist", survivor.Id, loser.Id);
        Assert.True(preview.IsSuccess);
        Assert.False(preview.Value!.CanMerge);
        Assert.NotEmpty(preview.Value.Blockers);

        var result = await ExecuteAsync("artist", survivor.Id, loser.Id);
        Assert.Equal(UseCaseStatus.Conflict, result.Status);
        Assert.False(loser.IsDeleted);
        Assert.Contains(_unitOfWork.Failed,
            entry => entry.Operation == "merge");
    }

    [Fact]
    public async Task PersonMerge_DeduplicatesCreditsMembersAndDropsLoserLink()
    {
        var artist = Artist.Create("Solo Act", Now);
        Workspace.Artists.Add(artist);
        var survivor = Person.Create("Jane Doe", null, Now);
        var loser = Person.Create("Jane Doe (duplicate)", artist.Id, Now);
        Workspace.Persons.AddRange([survivor, loser]);

        var lineUpId = Guid.CreateVersion7();
        var keptMember = LineUpMember.Create(lineUpId, survivor.Id, null, null, Now);
        var duplicateMember = LineUpMember.Create(lineUpId, loser.Id, null, null, Now);
        Workspace.LineUpMembers.AddRange([keptMember, duplicateMember]);

        var titleId = Guid.CreateVersion7();
        var roleId = Guid.CreateVersion7();
        var keptCredit = TitleCredit.Create(
            titleId, survivor.Id, roleId, null, "lead", null, Now);
        var duplicateCredit = TitleCredit.Create(
            titleId, loser.Id, roleId, null, "lead", null, Now);
        var movedCredit = SongCredit.Create(
            Guid.CreateVersion7(), loser.Id, roleId, null, null, null, Now);
        Workspace.TitleCredits.AddRange([keptCredit, duplicateCredit]);
        Workspace.SongCredits.Add(movedCredit);
        var source = Source.Create("Book", SourceType.Book, null, null, null, Now);
        var evidence = Evidence.Create(
            source.Id, EvidenceTargetType.TitleCredit, duplicateCredit.Id,
            null, null, Now);
        Workspace.Evidence.Add(evidence);

        Workspace.PersonDefaultRoles.AddRange([
            PersonDefaultRole.Create(survivor.Id, roleId, null, Now),
            PersonDefaultRole.Create(loser.Id, roleId, null, Now),
        ]);
        Workspace.PersonAliases.Add(
            PersonAlias.Create(
                loser.Id, "Janie", PersonAliasType.StageName,
                null, null, null, null, Now));

        var result = await ExecuteAsync("person", survivor.Id, loser.Id);
        Assert.True(result.IsSuccess);
        Assert.Null(survivor.ArtistId);
        Assert.Null(loser.ArtistId);
        Assert.True(loser.IsDeleted);
        Assert.Equal(survivor.Id, loser.MergedIntoId);
        Assert.True(duplicateMember.IsDeleted);
        Assert.True(duplicateCredit.IsDeleted);
        Assert.Equal(keptCredit.Id, evidence.TitleCreditId);
        Assert.Equal(survivor.Id, movedCredit.PersonId);
        Assert.Single(Workspace.PersonDefaultRoles, role => !role.IsDeleted);
        Assert.Equal(survivor.Id, Workspace.PersonAliases[0].PersonId);
    }

    [Fact]
    public async Task PersonMerge_BlockedWhenLinkedToDifferentArtists()
    {
        var survivor = Person.Create("Jane Doe", Guid.CreateVersion7(), Now);
        var loser = Person.Create("Jane Doe", Guid.CreateVersion7(), Now);
        Workspace.Persons.AddRange([survivor, loser]);

        var preview = await PreviewAsync("person", survivor.Id, loser.Id);
        Assert.False(preview.Value!.CanMerge);
        var result = await ExecuteAsync("person", survivor.Id, loser.Id);
        Assert.Equal(UseCaseStatus.Conflict, result.Status);
        Assert.False(loser.IsDeleted);
    }

    [Fact]
    public async Task TitleMerge_DeduplicatesCommunityAndTracklist()
    {
        var artistId = Guid.CreateVersion7();
        var titleTypeId = Guid.CreateVersion7();
        var survivor = Title.Create(artistId, titleTypeId, "Album", Now);
        var loser = Title.Create(artistId, titleTypeId, "Album (duplicate)", Now);
        survivor.Publish(Now);
        loser.Publish(Now);
        Workspace.Titles.AddRange([survivor, loser]);

        var sharedSongId = Guid.CreateVersion7();
        var movedSongId = Guid.CreateVersion7();
        Workspace.TitleSongs.AddRange([
            TitleSong.Create(survivor.Id, sharedSongId, 1, Now),
            TitleSong.Create(loser.Id, sharedSongId, 1, Now),
            TitleSong.Create(loser.Id, movedSongId, 1, Now),
        ]);

        var userId = Guid.CreateVersion7();
        Workspace.TitleRatings.AddRange([
            TitleRating.Create(userId, survivor.Id, 5m, Now),
            TitleRating.Create(userId, loser.Id, 4m, Now),
            TitleRating.Create(Guid.CreateVersion7(), loser.Id, 3m, Now),
        ]);
        Workspace.CollectionItems.AddRange([
            CollectionItem.Create(
                userId, survivor.Id, CollectionItemStatus.Owned, null, Now),
            CollectionItem.Create(
                userId, loser.Id, CollectionItemStatus.Wishlist, null, Now),
        ]);

        var genreId = Guid.CreateVersion7();
        Workspace.TitleGenres.AddRange([
            TitleGenre.Create(survivor.Id, genreId, Now),
            TitleGenre.Create(loser.Id, genreId, Now),
        ]);

        var releaseId = Guid.CreateVersion7();
        var otherReleaseId = Guid.CreateVersion7();
        Workspace.ReleaseTitles.AddRange([
            ReleaseTitle.Create(releaseId, survivor.Id, 1, Now),
            ReleaseTitle.Create(releaseId, loser.Id, 1, Now),
            ReleaseTitle.Create(otherReleaseId, loser.Id, 1, Now),
        ]);
        var track = Track.Create(
            Guid.CreateVersion7(), releaseId, loser.Id,
            Guid.CreateVersion7(), 1, Now);
        var otherTrack = Track.Create(
            Guid.CreateVersion7(), otherReleaseId, loser.Id,
            Guid.CreateVersion7(), 1, Now);
        Workspace.Tracks.AddRange([track, otherTrack]);

        var preview = await PreviewAsync("title", survivor.Id, loser.Id);
        Assert.True(preview.Value!.CanMerge);
        Assert.Contains(preview.Value.Conflicts,
            conflict => conflict.Contains("rated both"));

        var result = await ExecuteAsync("title", survivor.Id, loser.Id);
        Assert.True(result.IsSuccess);
        Assert.Equal(survivor.Id, loser.MergedIntoId);
        var liveTitleSongs = Workspace.TitleSongs
            .Where(row => !row.IsDeleted).ToList();
        Assert.Equal(2, liveTitleSongs.Count);
        Assert.All(liveTitleSongs,
            row => Assert.Equal(survivor.Id, row.TitleId));
        Assert.Equal(
            [1, 2],
            liveTitleSongs.Select(row => row.DefaultPosition).Order().ToArray());
        Assert.Equal(2, Workspace.TitleRatings.Count(
            rating => !rating.IsDeleted));
        Assert.All(
            Workspace.TitleRatings.Where(rating => !rating.IsDeleted),
            rating => Assert.Equal(survivor.Id, rating.TitleId));
        Assert.Single(Workspace.CollectionItems, item => !item.IsDeleted);
        Assert.Single(Workspace.TitleGenres, row => !row.IsDeleted);
        Assert.Equal(2, Workspace.ReleaseTitles.Count);
        Assert.All(Workspace.ReleaseTitles,
            row => Assert.Equal(survivor.Id, row.TitleId));
        Assert.All(Workspace.Tracks,
            row => Assert.Equal(survivor.Id, row.TitleId));
    }

    [Fact]
    public async Task TitleMerge_BlockedForDifferentArtistOrType()
    {
        var survivor = Title.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(), "Album", Now);
        var loser = Title.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(), "Album", Now);
        Workspace.Titles.AddRange([survivor, loser]);

        var preview = await PreviewAsync("title", survivor.Id, loser.Id);
        Assert.False(preview.Value!.CanMerge);
        Assert.Equal(2, preview.Value.Blockers.Count);
    }

    [Fact]
    public async Task SongMerge_RepointsRecordingsAndDeduplicates()
    {
        var survivor = Song.Create("Song", Now);
        var loser = Song.Create("Song (duplicate)", Now);
        Workspace.Songs.AddRange([survivor, loser]);

        var ratingUserId = Guid.CreateVersion7();
        var secondRatingUserId = Guid.CreateVersion7();
        Workspace.SongRatings.AddRange([
            SongRating.Create(ratingUserId, survivor.Id, 5m, Now),
            SongRating.Create(ratingUserId, loser.Id, 4m, Now),
            SongRating.Create(secondRatingUserId, loser.Id, 3m, Now),
        ]);

        var titleId = Guid.CreateVersion7();
        Workspace.TitleSongs.AddRange([
            TitleSong.Create(titleId, survivor.Id, 1, Now),
            TitleSong.Create(titleId, loser.Id, 2, Now),
            TitleSong.Create(Guid.CreateVersion7(), loser.Id, 1, Now),
        ]);
        var recording = Recording.Create(loser.Id, null, Now);
        Workspace.Recordings.Add(recording);
        var genreId = Guid.CreateVersion7();
        Workspace.SongGenres.AddRange([
            SongGenre.Create(survivor.Id, genreId, Now),
            SongGenre.Create(loser.Id, genreId, Now),
        ]);
        Workspace.Comments.Add(Comment.Create(
            Guid.CreateVersion7(), CommentTargetType.Song, loser.Id,
            "Classic", Now));

        var result = await ExecuteAsync("song", survivor.Id, loser.Id);
        Assert.True(result.IsSuccess);
        Assert.Equal(survivor.Id, loser.MergedIntoId);
        var liveSongRatings = Workspace.SongRatings.Where(rating => !rating.IsDeleted).ToList();
        Assert.Equal(2, liveSongRatings.Count);
        Assert.All(liveSongRatings, rating => Assert.Equal(survivor.Id, rating.SongId));
        Assert.Equal(5m, liveSongRatings.Single(rating => rating.UserId == ratingUserId).Score);
        Assert.Equal(3m, liveSongRatings.Single(rating => rating.UserId == secondRatingUserId).Score);
        Assert.Equal(survivor.Id, recording.SongId);
        Assert.Equal(2, Workspace.TitleSongs.Count(row => !row.IsDeleted));
        Assert.All(
            Workspace.TitleSongs.Where(row => !row.IsDeleted),
            row => Assert.Equal(survivor.Id, row.SongId));
        Assert.Single(Workspace.SongGenres, row => !row.IsDeleted);
        Assert.Equal(survivor.Id, Workspace.Comments[0].SongId);
    }

    [Fact]
    public async Task MergedArtistDetail_RedirectsToSurvivorWithItsVisibility()
    {
        var survivor = Artist.Create("The Band", Now);
        var loser = Artist.Create("The Band (duplicate)", Now);
        survivor.Publish(Now);
        loser.Publish(Now);
        Workspace.Artists.AddRange([survivor, loser]);
        await ExecuteAsync("artist", survivor.Id, loser.Id);

        var queries = new ArtistQueryHandlers(new FakeArtistStore(Workspace.Artists));
        var visitorView = await queries.HandleAsync(
            new GetArtistQuery(_visitor, loser.Id), CancellationToken.None);
        Assert.True(visitorView.IsSuccess);
        Assert.Equal(survivor.Id, visitorView.Value!.MergedIntoId);

        // Survivor archived: visitor no longer sees the redirect.
        survivor.Archive(Now);
        var hidden = await queries.HandleAsync(
            new GetArtistQuery(_visitor, loser.Id), CancellationToken.None);
        Assert.Equal(UseCaseStatus.NotFound, hidden.Status);
        var adminView = await queries.HandleAsync(
            new GetArtistQuery(_admin, loser.Id), CancellationToken.None);
        Assert.True(adminView.IsSuccess);
        Assert.Equal(survivor.Id, adminView.Value!.MergedIntoId);
    }

    [Fact]
    public async Task Merge_RejectsSameRecordUnknownTypeAndDeleted()
    {
        var artist = Artist.Create("The Band", Now);
        Workspace.Artists.Add(artist);

        var same = await PreviewAsync("artist", artist.Id, artist.Id);
        Assert.Equal(UseCaseStatus.ValidationFailed, same.Status);
        var unknown = await PreviewAsync(
            "genre", artist.Id, Guid.CreateVersion7());
        Assert.Equal(UseCaseStatus.ValidationFailed, unknown.Status);
        var missing = await PreviewAsync(
            "artist", artist.Id, Guid.CreateVersion7());
        Assert.Equal(UseCaseStatus.NotFound, missing.Status);
    }

    private sealed class FakeMergeStore : IMergeStore
    {
        public MergeWorkspace Workspace { get; } = new()
        {
            Remove = _ => { },
            Add = _ => { },
        };

        public FakeMergeStore()
        {
            // Pure associations are removed from their lists; replacement
            // release titles are appended.
            var workspace = Workspace;
            Workspace = new MergeWorkspace
            {
                Artists = workspace.Artists,
                Persons = workspace.Persons,
                Titles = workspace.Titles,
                Songs = workspace.Songs,
                LineUps = workspace.LineUps,
                LineUpMembers = workspace.LineUpMembers,
                LineUpMemberRoles = workspace.LineUpMemberRoles,
                TitleCredits = workspace.TitleCredits,
                SongCredits = workspace.SongCredits,
                RecordingCredits = workspace.RecordingCredits,
                PersonActivityPeriods = workspace.PersonActivityPeriods,
                PersonDefaultRoles = workspace.PersonDefaultRoles,
                PersonAliases = workspace.PersonAliases,
                ArtistAliases = workspace.ArtistAliases,
                TitleGenres = workspace.TitleGenres,
                SongGenres = workspace.SongGenres,
                TitleSongs = workspace.TitleSongs,
                Recordings = workspace.Recordings,
                RecordingArtists = workspace.RecordingArtists,
                ReleaseTitles = workspace.ReleaseTitles,
                Tracks = workspace.Tracks,
                TrackArtists = workspace.TrackArtists,
                TitleRatings = workspace.TitleRatings,
                CollectionItems = workspace.CollectionItems,
                Comments = workspace.Comments,
                CatalogImages = workspace.CatalogImages,
                Evidence = workspace.Evidence,
                Remove = entity =>
                {
                    switch (entity)
                    {
                        case RecordingArtist join:
                            workspace.RecordingArtists.Remove(join);
                            break;
                        case TrackArtist join:
                            workspace.TrackArtists.Remove(join);
                            break;
                        case ReleaseTitle row:
                            workspace.ReleaseTitles.Remove(row);
                            break;
                    }
                },
                Add = entity =>
                {
                    if (entity is ReleaseTitle row)
                    {
                        workspace.ReleaseTitles.Add(row);
                    }
                },
            };
        }

        public Task<MergeWorkspace> LoadWorkspaceAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult(Workspace);
    }

    private sealed class FakeArtistStore(List<Artist> artists) : IArtistStore
    {
        public Task<Artist?> FindByIdAsync(
            Guid artistId, bool includeDeleted,
            CancellationToken cancellationToken) =>
            Task.FromResult(artists.FirstOrDefault(artist =>
                artist.Id == artistId && (includeDeleted || !artist.IsDeleted)));

        public void Add(Artist artist) => artists.Add(artist);

        public Task<(IReadOnlyList<Artist> Items, int TotalCount)> SearchAsync(
            string? searchTerm, bool includeUnpublished, int page, int pageSize,
            CancellationToken cancellationToken) =>
            Task.FromResult(((IReadOnlyList<Artist>)artists, artists.Count));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeUnitOfWork : ICatalogUnitOfWork
    {
        public List<AuditEntry> Committed { get; } = [];
        public List<AuditEntry> Failed { get; } = [];

        public Task CommitAsync(
            AuditEntry auditEntry, CancellationToken cancellationToken)
        {
            Committed.Add(auditEntry);
            return Task.CompletedTask;
        }

        public Task RecordFailedAttemptAsync(
            AuditEntry auditEntry, CancellationToken cancellationToken)
        {
            Failed.Add(auditEntry);
            return Task.CompletedTask;
        }
    }
}
