using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Tests.Catalog;

public sealed class CatalogCoreTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Undesignated_line_up_name_is_formed_from_start_and_end_dates()
    {
        var lineUp = LineUp.CreateUndesignated(
            Guid.CreateVersion7(),
            PartialDate.Parse("1968"),
            PartialDate.Parse("1975-03"),
            Now);

        Assert.Equal("1968 – 1975-03", lineUp.Name);
        Assert.Null(lineUp.Differentiator);
        Assert.False(lineUp.HasDefiniteChronologyWarning);
    }

    [Fact]
    public void Line_up_chronology_warning_is_definite_only()
    {
        var lineUp = LineUp.Create(
            Guid.CreateVersion7(),
            "Mark I",
            PartialDate.Parse("1975"),
            PartialDate.Parse("1968"),
            Now);

        Assert.True(lineUp.HasDefiniteChronologyWarning);
    }

    [Fact]
    public void Differentiator_is_trimmed_limited_and_shown_in_display_name()
    {
        var lineUp = LineUp.Create(
            Guid.CreateVersion7(),
            "Mark II",
            startDate: null,
            endDate: null,
            Now);

        lineUp.SetDifferentiator("  (b)  ", Now);

        Assert.Equal("(b)", lineUp.Differentiator);
        Assert.Equal("Mark II (b)", lineUp.DisplayName);
        Assert.Throws<DomainException>(() =>
            lineUp.SetDifferentiator(new string('x', LineUp.DifferentiatorMaxLength + 1), Now));
        Assert.Throws<DomainException>(() => lineUp.SetDifferentiator("   ", Now));
    }

    [Fact]
    public void Title_requires_exactly_one_artist_and_a_title_type()
    {
        var title = Title.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), "Example Album", Now);

        Assert.Equal(CatalogStatus.Draft, title.Status);
        Assert.Throws<DomainException>(() =>
            Title.Create(Guid.Empty, Guid.CreateVersion7(), "Example Album", Now));
        Assert.Throws<DomainException>(() =>
            Title.Create(Guid.CreateVersion7(), Guid.Empty, "Example Album", Now));
    }

    [Fact]
    public void Title_song_position_must_be_positive_and_gaps_are_allowed()
    {
        var titleSong = TitleSong.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), 10, Now);

        Assert.Equal(10, titleSong.DefaultPosition);
        titleSong.ChangeDefaultPosition(30, Now);
        Assert.Equal(30, titleSong.DefaultPosition);
        Assert.Throws<DomainException>(() =>
            TitleSong.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), 0, Now));
        Assert.Throws<DomainException>(() => titleSong.ChangeDefaultPosition(-1, Now));
    }

    [Fact]
    public void New_title_type_defaults_to_not_eligible()
    {
        var titleType = TitleType.Create("Live_Album", "Live album", Now);

        Assert.Equal("live_album", titleType.Code);
        Assert.True(titleType.IsActive);
        Assert.False(titleType.IsCollectionEligible);
        Assert.False(titleType.IsRatingEligible);
    }

    [Fact]
    public void Title_type_seed_rating_eligibility_follows_collection_eligibility()
    {
        Assert.Equal(9, TitleType.Seeds.Count);
        Assert.All(
            TitleType.Seeds,
            seed => Assert.Equal(seed.IsCollectionEligible, seed.IsRatingEligible));
        Assert.False(TitleType.Seeds.Single(seed => seed.Code == "other").IsCollectionEligible);
        Assert.True(TitleType.Seeds.Single(seed => seed.Code == "box_set").IsRatingEligible);
    }

    [Theory]
    [InlineData("live album")]
    [InlineData("_album")]
    [InlineData("album_")]
    [InlineData("live__album")]
    public void Invalid_title_type_codes_are_rejected(string code)
    {
        Assert.Throws<DomainException>(() => TitleType.Create(code, "Name", Now));
    }
}
