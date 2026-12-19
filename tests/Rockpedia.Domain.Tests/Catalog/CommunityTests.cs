using Rockpedia.Domain.Common;
using Rockpedia.Domain.Community;

namespace Rockpedia.Domain.Tests.Catalog;

public sealed class CommunityTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 21, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void TitleRating_AcceptsWholeScoresBetweenOneAndFive(double score)
    {
        var rating = TitleRating.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), (decimal)score, Now);
        Assert.Equal((decimal)score, rating.Score);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.5)]
    [InlineData(2.5)]
    [InlineData(5.5)]
    [InlineData(10)]
    public void TitleRating_RejectsScoresOutsideWholeOneToFiveScale(double score)
    {
        Assert.Throws<DomainException>(() => TitleRating.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(), (decimal)score, Now));
    }

    [Fact]
    public void TitleRating_RemoveThenRateAgain_RestoresRow()
    {
        var rating = TitleRating.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), 4m, Now);
        rating.SoftDelete(Now);
        Assert.True(rating.IsDeleted);
        rating.ChangeScore(5m, Now);
        Assert.False(rating.IsDeleted);
        Assert.Equal(5m, rating.Score);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void SongRating_AcceptsWholeScoresBetweenOneAndFive(double score)
    {
        var rating = SongRating.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), (decimal)score, Now);
        Assert.Equal((decimal)score, rating.Score);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.5)]
    [InlineData(2.5)]
    [InlineData(5.5)]
    [InlineData(10)]
    public void SongRating_RejectsScoresOutsideWholeOneToFiveScale(double score)
    {
        Assert.Throws<DomainException>(() => SongRating.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(), (decimal)score, Now));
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

        comment.Remove(Now.AddHours(4));
        Assert.Equal(CommentModerationState.Removed, comment.ModerationState);
        Assert.False(comment.IsDeleted);
        Assert.Throws<DomainException>(() => comment.Remove(Now.AddHours(5)));

        comment.SoftDelete(Now.AddHours(6));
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
