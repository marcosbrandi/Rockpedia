using Rockpedia.Application.Dashboard;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Community;

namespace Rockpedia.Application.Tests.Dashboard;

public sealed class DashboardHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

    private sealed class FakeDashboardStore(DashboardSnapshot snapshot)
        : IDashboardStore
    {
        public Task<DashboardSnapshot> LoadAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult(snapshot);
    }

    private sealed class Fixture
    {
        public Artist Sabbath { get; } = Published(Artist.Create("Black Sabbath", Now));
        public Artist DraftArtist { get; } = Artist.Create("Draft Artist", Now);
        public TitleType Album { get; } =
            TitleType.CreateFromSeed(TitleType.Seeds[0], Now);
        public Genre Metal { get; } = Genre.Create("Heavy Metal", null, null, 0, Now);
        public Genre Doom { get; }
        public Title Paranoid { get; }
        public Title Master { get; }
        public Title DraftTitle { get; }
        public Song WarPigs { get; } = Published(Song.Create("War Pigs", Now));
        public List<TitleRating> Ratings { get; } = [];
        public List<SongRating> SongRatings { get; } = [];
        public List<CollectionItem> Collection { get; } = [];
        public List<Comment> Comments { get; } = [];

        public Fixture()
        {
            Doom = Genre.Create("Doom Metal", Metal.Id, null, 0, Now);
            Paranoid = Published(Title.Create(
                Sabbath.Id, Album.Id, "Paranoid", Now, PartialDate.Create(1970)));
            Master = Published(Title.Create(
                Sabbath.Id, Album.Id, "Master of Reality", Now,
                PartialDate.Create(1971)));
            DraftTitle = Title.Create(Sabbath.Id, Album.Id, "Draft Album", Now);
            for (var i = 0; i < 6; i++)
            {
                var userId = Guid.CreateVersion7();
                Ratings.Add(TitleRating.Create(userId, Paranoid.Id, 5m, Now));
                Ratings.Add(TitleRating.Create(userId, Master.Id, 4m, Now));
                SongRatings.Add(SongRating.Create(userId, WarPigs.Id, 5m, Now));
                Collection.Add(CollectionItem.Create(
                    userId, Paranoid.Id, CollectionItemStatus.Owned, null, Now));
            }

            Ratings.Add(TitleRating.Create(
                Guid.CreateVersion7(), DraftTitle.Id, 5m, Now));
            Comments.Add(Comment.Create(
                Guid.CreateVersion7(), CommentTargetType.Title, Paranoid.Id,
                "Classic.", Now));
            var hidden = Comment.Create(
                Guid.CreateVersion7(), CommentTargetType.Title, Paranoid.Id,
                "Hidden.", Now);
            hidden.Hide(Now);
            Comments.Add(hidden);
        }

        public DashboardSnapshot Snapshot() => new(
            [Sabbath, DraftArtist], [], [Paranoid, Master, DraftTitle],
            [Album], [WarPigs], [], [], Ratings, SongRatings, Collection, Comments,
            [TitleSong.Create(Paranoid.Id, WarPigs.Id, 1, Now)],
            [TitleGenre.Create(Paranoid.Id, Doom.Id, Now)],
            [], [Metal, Doom], RegisteredUsers: 10);
    }

    private static T Published<T>(T entity) where T : CatalogEntity
    {
        entity.Publish(Now);
        return entity;
    }

    private static async Task<DashboardResult> GetAsync(
        Fixture fixture, GetDashboardQuery? query = null)
    {
        var handlers = new DashboardQueryHandlers(
            new FakeDashboardStore(fixture.Snapshot()));
        var result = await handlers.HandleAsync(
            query ?? new GetDashboardQuery(), CancellationToken.None);
        Assert.True(result.IsSuccess);
        return result.Value!;
    }

    [Fact]
    public async Task TotalsAndCommunity_ExcludeDraftAndHidden()
    {
        var dashboard = await GetAsync(new Fixture());

        Assert.Equal(1, dashboard.Totals.Artists);
        Assert.Equal(2, dashboard.Totals.Titles);
        Assert.Equal(18, dashboard.Community.Ratings);
        Assert.Equal(1, dashboard.Community.VisibleComments);
        Assert.Equal(6, dashboard.Community.Collectors);
        Assert.Equal(12, dashboard.RatingDistribution.Single(r => r.Score == 5m).Count);
        Assert.Equal(2, dashboard.TitlesByType.Single().Count);
        Assert.Equal(2, dashboard.TitlesByDecade.Single(d => d.Decade == 1970).Count);
        Assert.Equal(0, dashboard.TitlesWithUnknownYear);
    }

    [Fact]
    public async Task TopLists_PoolArtistAndSongScores()
    {
        var fixture = new Fixture();
        var dashboard = await GetAsync(fixture);

        Assert.Equal("Paranoid", dashboard.TopTitles[0].Name);
        Assert.Equal(5m, dashboard.TopTitles[0].AverageScore);
        var artist = Assert.Single(dashboard.TopArtists);
        Assert.Equal(4.5m, artist.AverageScore);
        Assert.Equal(12, artist.VoteCount);
        var song = Assert.Single(dashboard.TopSongs);
        Assert.Equal("War Pigs", song.Name);
        Assert.Equal(5m, song.AverageScore);
        Assert.Equal(6, song.VoteCount);
    }

    [Fact]
    public async Task ConfiguredRankingTier_DrivesSharedMinimumVoteThreshold()
    {
        var snapshot = new Fixture().Snapshot() with
        {
            RankingThresholdTiers =
            [
                RankingThresholdTier.Create(1, 0, 0, 1, Now),
                RankingThresholdTier.Create(2, 10, 18, 3, Now),
                RankingThresholdTier.Create(3, 200, 500, 4, Now),
                RankingThresholdTier.Create(4, 500, 1500, 5, Now),
                RankingThresholdTier.Create(5, 1000, 5000, 10, Now)
            ]
        };
        var handlers = new DashboardQueryHandlers(new FakeDashboardStore(snapshot));
        var result = await handlers.HandleAsync(new GetDashboardQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value!.EffectiveMinVotes);
        var song = Assert.Single(result.Value.TopSongs);
        Assert.Equal(6, song.VoteCount); // SongRating is independent from TitleRating.
    }

    [Fact]
    public async Task MostCollected_RespectsPrivacyMinimum()
    {
        var dashboard = await GetAsync(new Fixture());

        var row = Assert.Single(dashboard.MostCollected);
        Assert.Equal("Paranoid", row.TitleName);
        Assert.Equal(6, row.CollectorCount);
        var commented = Assert.Single(dashboard.MostCommented);
        Assert.Equal(1, commented.CommentCount);
    }

    [Fact]
    public async Task GenreFilter_IncludesSubgenresInParent()
    {
        var fixture = new Fixture();
        var dashboard = await GetAsync(
            fixture, new GetDashboardQuery(GenreIds: [fixture.Metal.Id]));

        Assert.Equal("Paranoid", Assert.Single(dashboard.TopTitles).Name);
        var metal = dashboard.TopGenres.Single(g => g.Name == "Heavy Metal");
        Assert.Equal(1, metal.TitleCount);
    }

    [Fact]
    public async Task MinVotesAndSearch_FilterRankedLists()
    {
        var fixture = new Fixture();
        var dashboard = await GetAsync(
            fixture, new GetDashboardQuery(MinVotes: 7, Search: "master"));

        Assert.Empty(dashboard.TopTitles);
        Assert.Equal(7, dashboard.EffectiveMinVotes);
    }
}
