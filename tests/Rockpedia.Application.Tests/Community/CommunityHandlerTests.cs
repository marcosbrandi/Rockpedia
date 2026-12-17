using Rockpedia.Application.Artists;
using Rockpedia.Application.Common;
using Rockpedia.Application.Community;
using Rockpedia.Application.Songs;
using Rockpedia.Application.Titles;
using Rockpedia.Application.TitleTypes;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Community;

namespace Rockpedia.Application.Tests.Community;

public sealed class CommunityHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 21, 0, 0, TimeSpan.Zero);

    private readonly FakeCommunityStore _store = new();
    private readonly FakeTitleStore _titles = new();
    private readonly FakeArtistStore _artists = new();
    private readonly FakeSongStore _songs = new();
    private readonly FakeTitleTypeStore _titleTypes = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly CommunityCommandHandlers _commands;
    private readonly CommunityQueryHandlers _queries;
    private readonly LocalUser _user;
    private readonly ActorContext _userActor;
    private readonly Title _title;

    public CommunityHandlerTests()
    {
        _commands = new CommunityCommandHandlers(
            _store, _titles, _artists, _songs, _titleTypes, _unitOfWork,
            new FixedTimeProvider(Now));
        _queries = new CommunityQueryHandlers(_store, _titles, _titleTypes, _songs);

        _user = LocalUser.Create("https://issuer.example", "user-1", "Marcos", Now);
        _store.Users.Add(_user);
        _userActor = ActorContext.User(_user.Id, "user-1", Guid.CreateVersion7());

        var artist = Artist.Create("Black Sabbath", Now);
        artist.Publish(Now);
        _artists.Artists.Add(artist);

        var album = TitleType.CreateFromSeed(TitleType.Seeds[0], Now);
        _titleTypes.TitleTypes.Add(album);

        _title = Title.Create(artist.Id, album.Id, "Paranoid", Now);
        _title.Publish(Now);
        _titles.Titles.Add(_title);
    }

    [Fact]
    public async Task Rate_ThenSummary_ShowsAverageCountAndMyScore()
    {
        var rated = await _commands.HandleAsync(
            new RateTitleCommand(_userActor, _title.Id, 5m), CancellationToken.None);
        Assert.True(rated.IsSuccess);

        var summary = await _queries.HandleAsync(
            new GetTitleRatingSummaryQuery(_userActor, _title.Id), CancellationToken.None);
        Assert.True(summary.IsSuccess);
        Assert.Equal(5m, summary.Value!.AverageScore);
        Assert.Equal(1, summary.Value.RatingCount);
        Assert.Equal(5m, summary.Value.MyScore);
        Assert.True(summary.Value.IsRatingEligible);
        Assert.Contains(_unitOfWork.Committed, entry => entry.Operation == "create");
    }

    [Fact]
    public async Task Rate_AsVisitor_IsForbidden()
    {
        var result = await _commands.HandleAsync(
            new RateTitleCommand(
                ActorContext.Visitor(Guid.CreateVersion7()), _title.Id, 8m),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Forbidden, result.Status);
    }

    [Fact]
    public async Task Rate_IneligibleTitleType_FailsValidation()
    {
        var other = TitleType.CreateFromSeed(
            TitleType.Seeds.First(seed => seed.Code == "other"), Now);
        _titleTypes.TitleTypes.Add(other);
        var title = Title.Create(_title.ArtistId, other.Id, "Oddity", Now);
        title.Publish(Now);
        _titles.Titles.Add(title);

        var result = await _commands.HandleAsync(
            new RateTitleCommand(_userActor, title.Id, 4m), CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, result.Status);
    }

    [Fact]
    public async Task RateSong_ThenSummary_UsesIndependentSongRating()
    {
        var song = Song.Create("War Pigs", Now);
        song.Publish(Now);
        _songs.Songs.Add(song);

        var rated = await _commands.HandleAsync(
            new RateSongCommand(_userActor, song.Id, 4m), CancellationToken.None);
        Assert.True(rated.IsSuccess);

        var summary = await _queries.HandleAsync(
            new GetSongRatingSummaryQuery(_userActor, song.Id), CancellationToken.None);
        Assert.True(summary.IsSuccess);
        Assert.Equal(4m, summary.Value!.AverageScore);
        Assert.Equal(1, summary.Value.RatingCount);
        Assert.Equal(4m, summary.Value.MyScore);
        Assert.Contains(_unitOfWork.Committed, entry => entry.EntityType == nameof(SongRating));
    }

    [Fact]
    public async Task RateSong_AsVisitor_IsForbidden()
    {
        var song = Song.Create("War Pigs", Now);
        song.Publish(Now);
        _songs.Songs.Add(song);

        var result = await _commands.HandleAsync(
            new RateSongCommand(ActorContext.Visitor(Guid.CreateVersion7()), song.Id, 5m),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Forbidden, result.Status);
    }

    [Fact]
    public async Task Rate_InvalidScore_FailsValidation()
    {
        var result = await _commands.HandleAsync(
            new RateTitleCommand(_userActor, _title.Id, 7.3m), CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, result.Status);
    }

    [Fact]
    public async Task Collection_SetListAndRemove_IsPrivateToOwner()
    {
        var set = await _commands.HandleAsync(
            new SetCollectionItemCommand(_userActor, _title.Id, "owned", "UK pressing"),
            CancellationToken.None);
        Assert.True(set.IsSuccess);
        Assert.Equal("owned", set.Value!.Status);

        var mine = await _queries.HandleAsync(
            new GetMyCollectionQuery(_userActor), CancellationToken.None);
        var item = Assert.Single(mine.Value!);
        Assert.Equal("Paranoid", item.TitleName);
        Assert.Equal("Black Sabbath", item.ArtistName);

        var stranger = ActorContext.User(
            Guid.CreateVersion7(), "user-2", Guid.CreateVersion7());
        var theirs = await _queries.HandleAsync(
            new GetMyCollectionQuery(stranger), CancellationToken.None);
        Assert.Empty(theirs.Value!);

        var removed = await _commands.HandleAsync(
            new RemoveCollectionItemCommand(_userActor, _title.Id),
            CancellationToken.None);
        Assert.True(removed.Value!.IsDeleted);
    }

    [Fact]
    public async Task Comment_AuthorEdits_AdminHides_PublicListExcludesHidden()
    {
        var added = await _commands.HandleAsync(
            new AddCommentCommand(_userActor, "title", _title.Id, "Essential."),
            CancellationToken.None);
        Assert.True(added.IsSuccess);
        Assert.True(added.Value!.IsMine);
        var commentId = added.Value.Id;

        var stranger = ActorContext.User(
            Guid.CreateVersion7(), "user-2", Guid.CreateVersion7());
        var forbiddenEdit = await _commands.HandleAsync(
            new EditCommentCommand(stranger, commentId, "Hijacked."),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Forbidden, forbiddenEdit.Status);

        var admin = ActorContext.Admin("admin-1", Guid.CreateVersion7());
        var hidden = await _commands.HandleAsync(
            new HideCommentCommand(admin, commentId), CancellationToken.None);
        Assert.Equal("hidden", hidden.Value!.ModerationState);
        Assert.Contains(
            _unitOfWork.Committed, entry => entry.Operation == "moderate_hide");

        var publicList = await _queries.HandleAsync(
            new ListCommentsQuery(null, "title", _title.Id), CancellationToken.None);
        Assert.Empty(publicList.Value!);

        var authorList = await _queries.HandleAsync(
            new ListCommentsQuery(_userActor, "title", _title.Id),
            CancellationToken.None);
        Assert.Single(authorList.Value!);

        var adminList = await _queries.HandleAsync(
            new ListCommentsQuery(admin, "title", _title.Id, IncludeHidden: true),
            CancellationToken.None);
        Assert.Single(adminList.Value!);
    }

    [Fact]
    public async Task Comment_AdminRemovalDoesNotBecomeAuthorDeletion()
    {
        var added = await _commands.HandleAsync(
            new AddCommentCommand(_userActor, "title", _title.Id, "Needs moderation."),
            CancellationToken.None);
        Assert.True(added.IsSuccess);

        var admin = ActorContext.Admin("admin-1", Guid.CreateVersion7());
        var removed = await _commands.HandleAsync(
            new DeleteCommentCommand(admin, added.Value!.Id),
            CancellationToken.None);

        Assert.True(removed.IsSuccess);
        Assert.Equal("removed", removed.Value!.ModerationState);
        Assert.False(removed.Value.IsDeleted);
        Assert.Contains(
            _unitOfWork.Committed,
            entry => entry.Operation == "moderate_remove");
    }

    [Fact]
    public async Task Comment_OnUnpublishedTarget_IsNotFound()
    {
        var draft = Title.Create(
            _title.ArtistId, _title.TitleTypeId, "Draft title", Now);
        _titles.Titles.Add(draft);

        var result = await _commands.HandleAsync(
            new AddCommentCommand(_userActor, "title", draft.Id, "Too soon."),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task GetOrCreateLocalUser_ReturnsExistingForSameIdentity()
    {
        var admin = ActorContext.Admin("admin-1", Guid.CreateVersion7());
        var result = await _commands.HandleAsync(
            new GetOrCreateLocalUserCommand(
                admin, "https://issuer.example", "user-1", "Marcos"),
            CancellationToken.None);
        Assert.True(result.IsSuccess);
        Assert.Equal(_user.Id, result.Value!.Id);
        Assert.Single(_store.Users);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeCommunityStore : ICommunityStore
    {
        public List<LocalUser> Users { get; } = [];
        public List<TitleRating> Ratings { get; } = [];
        public List<SongRating> SongRatings { get; } = [];
        public List<CollectionItem> Items { get; } = [];
        public List<Comment> Comments { get; } = [];

        public Task<LocalUser?> FindUserByIdAsync(
            Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(Users.FirstOrDefault(user => user.Id == userId));

        public Task<LocalUser?> FindUserByExternalIdentityAsync(
            string issuer, string subject, CancellationToken cancellationToken) =>
            Task.FromResult(Users.FirstOrDefault(
                user => user.Issuer == issuer && user.Subject == subject));

        public void AddUser(LocalUser user) => Users.Add(user);

        public Task<TitleRating?> FindRatingAsync(
            Guid userId, Guid titleId, bool includeDeleted,
            CancellationToken cancellationToken) =>
            Task.FromResult(Ratings.FirstOrDefault(rating =>
                rating.UserId == userId && rating.TitleId == titleId &&
                (includeDeleted || !rating.IsDeleted)));

        public void AddRating(TitleRating rating) => Ratings.Add(rating);

        public Task<SongRating?> FindSongRatingAsync(
            Guid userId, Guid songId, bool includeDeleted, CancellationToken cancellationToken) =>
            Task.FromResult(SongRatings.FirstOrDefault(r =>
                r.UserId == userId && r.SongId == songId && (includeDeleted || !r.IsDeleted)));

        public void AddSongRating(SongRating rating) => SongRatings.Add(rating);

        public Task<IReadOnlyList<SongRating>> ListLiveRatingsForSongAsync(
            Guid songId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<SongRating>>(SongRatings
                .Where(r => r.SongId == songId && !r.IsDeleted).ToList());

        public Task<IReadOnlyList<TitleRating>> ListLiveRatingsForTitleAsync(
            Guid titleId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TitleRating>>(Ratings
                .Where(rating => rating.TitleId == titleId && !rating.IsDeleted)
                .ToList());

        public Task<IReadOnlyList<RankingEntryResult>> ListRankingAsync(
            int minVotes, int limit, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<RankingEntryResult>>([]);

        public Task<CollectionItem?> FindCollectionItemAsync(
            Guid userId, Guid titleId, bool includeDeleted,
            CancellationToken cancellationToken) =>
            Task.FromResult(Items.FirstOrDefault(item =>
                item.UserId == userId && item.TitleId == titleId &&
                (includeDeleted || !item.IsDeleted)));

        public void AddCollectionItem(CollectionItem item) => Items.Add(item);

        public Task<IReadOnlyList<CollectionRow>> ListCollectionAsync(
            Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CollectionRow>>(Items
                .Where(item => item.UserId == userId && !item.IsDeleted)
                .Select(item => new CollectionRow(
                    item, "Paranoid", Guid.Empty, "Black Sabbath"))
                .ToList());

        public Task<Comment?> FindCommentByIdAsync(
            Guid commentId, bool includeDeleted, CancellationToken cancellationToken) =>
            Task.FromResult(Comments.FirstOrDefault(comment =>
                comment.Id == commentId && (includeDeleted || !comment.IsDeleted)));

        public void AddComment(Comment comment) => Comments.Add(comment);

        public Task<IReadOnlyList<CommentRow>> ListCommentsAsync(
            CommentTargetType targetType, Guid targetId, bool includeHidden,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CommentRow>>(Comments
                .Where(comment => !comment.IsDeleted &&
                                  comment.TargetType == targetType &&
                                  comment.TargetId == targetId)
                .Select(comment => new CommentRow(comment, "Marcos"))
                .ToList());
    }

    private sealed class FakeTitleStore : ITitleStore
    {
        public List<Title> Titles { get; } = [];

        public Task<Title?> FindByIdAsync(
            Guid titleId, bool includeDeleted, CancellationToken cancellationToken) =>
            Task.FromResult(Titles.FirstOrDefault(title =>
                title.Id == titleId && (includeDeleted || !title.IsDeleted)));

        public void Add(Title title) => Titles.Add(title);

        public Task<(IReadOnlyList<Title> Items, int TotalCount)> SearchAsync(
            string? searchTerm, Guid? artistId, bool includeUnpublished,
            int page, int pageSize, CancellationToken cancellationToken,
            IReadOnlyList<IReadOnlyList<Guid>>? genreGroups = null,
            bool matchAllGenres = false) =>
            throw new NotImplementedException();
    }

    private sealed class FakeArtistStore : IArtistStore
    {
        public List<Artist> Artists { get; } = [];

        public Task<Artist?> FindByIdAsync(
            Guid artistId, bool includeDeleted, CancellationToken cancellationToken) =>
            Task.FromResult(Artists.FirstOrDefault(artist =>
                artist.Id == artistId && (includeDeleted || !artist.IsDeleted)));

        public void Add(Artist artist) => Artists.Add(artist);

        public Task<(IReadOnlyList<Artist> Items, int TotalCount)> SearchAsync(
            string? searchTerm, bool includeUnpublished, int page, int pageSize,
            CancellationToken cancellationToken) =>
            throw new NotImplementedException();
    }

    private sealed class FakeSongStore : ISongStore
    {
        public List<Song> Songs { get; } = [];

        public Task<Song?> FindByIdAsync(
            Guid songId, bool includeDeleted, CancellationToken cancellationToken) =>
            Task.FromResult(Songs.FirstOrDefault(song =>
                song.Id == songId && (includeDeleted || !song.IsDeleted)));

        public void Add(Song song) => Songs.Add(song);

        public Task<(IReadOnlyList<Song> Items, int TotalCount)> SearchAsync(
            string? searchTerm, bool includeUnpublished, int page, int pageSize,
            CancellationToken cancellationToken,
            IReadOnlyList<IReadOnlyList<Guid>>? genreGroups = null,
            bool matchAllGenres = false) =>
            throw new NotImplementedException();
    }

    private sealed class FakeTitleTypeStore : ITitleTypeStore
    {
        public List<TitleType> TitleTypes { get; } = [];

        public Task<TitleType?> FindByIdAsync(
            Guid titleTypeId, bool includeDeleted, CancellationToken cancellationToken) =>
            Task.FromResult(TitleTypes.FirstOrDefault(titleType =>
                titleType.Id == titleTypeId && (includeDeleted || !titleType.IsDeleted)));

        public void Add(TitleType titleType) => TitleTypes.Add(titleType);

        public Task<IReadOnlyList<TitleType>> ListAsync(
            bool includeInactive, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TitleType>>(TitleTypes);
    }

    private sealed class FakeUnitOfWork : ICatalogUnitOfWork
    {
        public List<AuditEntry> Committed { get; } = [];
        public List<AuditEntry> FailedAttempts { get; } = [];

        public Task CommitAsync(AuditEntry auditEntry, CancellationToken cancellationToken)
        {
            Committed.Add(auditEntry);
            return Task.CompletedTask;
        }

        public Task RecordFailedAttemptAsync(
            AuditEntry auditEntry, CancellationToken cancellationToken)
        {
            FailedAttempts.Add(auditEntry);
            return Task.CompletedTask;
        }
    }
}
