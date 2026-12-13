using Rockpedia.Domain.Common;
using Rockpedia.Domain.Community;

namespace Rockpedia.Domain.Tests.Catalog;

public sealed class CommunityTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 21, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0)]
    [InlineData(0.5)]
    [InlineData(7.5)]
    [InlineData(10)]
    public void Rating_AcceptsHalfPointScoresBetweenZeroAndTen(double score)
    {
        var rating = TitleRating.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(), (decimal)score, Now);
        Assert.Equal((decimal)score, rating.Score);
    }

    [Theory]
    [InlineData(-0.5)]
    [InlineData(10.5)]
    [InlineData(7.3)]
    public void Rating_RejectsScoresOutsideHalfPointScale(double score)
    {
        Assert.Throws<DomainException>(() =>
            TitleRating.Create(
                Guid.CreateVersion7(), Guid.CreateVersion7(), (decimal)score, Now));
    }

    [Fact]
    public void Rating_RemoveThenRateAgain_RestoresRow()
    {
        var rating = TitleRating.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(), 8m, Now);
        rating.SoftDelete(Now);
        Assert.True(rating.IsDeleted);
        rating.ChangeScore(9.5m, Now);
        Assert.False(rating.IsDeleted);
        Assert.Equal(9.5m, rating.Score);
    }

    [Fact]
    public void CollectionItem_ParsesStatusAndTrimsNote()
    {
        var item = CollectionItem.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(),
            CollectionItemStatusExtensions.ParseCollectionItemStatus("wishlist"),
            "  first pressing  ", Now);
        Assert.Equal(CollectionItemStatus.Wishlist, item.Status);
        Assert.Equal("first pressing", item.PersonalNote);
        Assert.Equal(Now, item.AddedAt);
        Assert.Throws<DomainException>(() =>
            CollectionItemStatusExtensions.ParseCollectionItemStatus("borrowed"));
    }

    [Fact]
    public void Comment_HasExactlyOneTarget()
    {
        var titleId = Guid.CreateVersion7();
        var comment = Comment.Create(
            Guid.CreateVersion7(), CommentTargetType.Title, titleId, "Great album.", Now);
        Assert.Equal(titleId, comment.TitleId);
        Assert.Null(comment.ArtistId);
        Assert.Null(comment.SongId);
        Assert.Equal(CommentTargetType.Title, comment.TargetType);
        Assert.Equal(titleId, comment.TargetId);
        Assert.Equal(CommentModerationState.Visible, comment.ModerationState);
    }

    [Fact]
    public void Comment_EditSetsEditedAt_AndModerationToggles()
    {
        var comment = Comment.Create(
            Guid.CreateVersion7(), CommentTargetType.Song, Guid.CreateVersion7(),
            "First version.", Now);
        comment.Edit("Second version.", Now.AddHours(1));
        Assert.Equal(Now.AddHours(1), comment.EditedAt);

        comment.Hide(Now.AddHours(2));
        Assert.Equal(CommentModerationState.Hidden, comment.ModerationState);
        Assert.Throws<DomainException>(() => comment.Hide(Now));
        comment.Unhide(Now.AddHours(3));
        Assert.Equal(CommentModerationState.Visible, comment.ModerationState);

        comment.SoftDelete(Now.AddHours(4));
        Assert.Throws<DomainException>(() => comment.Edit("Too late.", Now));
    }

    [Fact]
    public void LocalUser_IssuerAndSubjectComeAsPair()
    {
        var development = LocalUser.Create(null, null, "Development user", Now);
        Assert.Null(development.Issuer);
        Assert.Throws<DomainException>(() =>
            LocalUser.Create("https://issuer.example", null, "User", Now));
    }
}
