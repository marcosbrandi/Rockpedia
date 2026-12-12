using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Tests.Common;

public sealed class PartialDateTests
{
    [Theory]
    [InlineData("1969", null, "1969", "exact")]
    [InlineData("1969-04", "circa", "1969-04", "circa")]
    [InlineData("1978-04-01", "before", "1978-04-01", "before")]
    [InlineData("1980", "on_or_after", "1980", "on_or_after")]
    public void Parses_and_round_trips_storage_form(
        string value,
        string? precision,
        string expectedValue,
        string expectedPrecision)
    {
        var date = PartialDate.Parse(value, precision);

        Assert.Equal(expectedValue, date.ToStorageValue());
        Assert.Equal(expectedPrecision, date.PrecisionStorageValue);
    }

    [Theory]
    [InlineData("69")]
    [InlineData("1969-13")]
    [InlineData("1969-02-30")]
    [InlineData("1969/04/01")]
    public void Invalid_dates_are_rejected(string value)
    {
        Assert.Throws<DomainException>(() => PartialDate.Parse(value));
    }

    [Fact]
    public void Unknown_precision_is_rejected()
    {
        Assert.Throws<DomainException>(() => PartialDate.Parse("1969", "approximately"));
    }

    [Fact]
    public void Day_requires_month()
    {
        Assert.Throws<DomainException>(() => PartialDate.Create(1969, day: 1));
    }

    [Fact]
    public void Definite_inconsistency_is_detected_by_interval()
    {
        var end = PartialDate.Parse("1968");
        var start = PartialDate.Parse("1969-04");

        Assert.True(end.IsDefinitelyBefore(start));
        Assert.False(start.IsDefinitelyBefore(end));
    }

    [Fact]
    public void Ambiguous_overlap_is_not_a_definite_inconsistency()
    {
        var year = PartialDate.Parse("1969");
        var month = PartialDate.Parse("1969-04");

        Assert.False(year.IsDefinitelyBefore(month));
        Assert.False(month.IsDefinitelyBefore(year));
    }

    [Fact]
    public void Circa_never_counts_as_definite()
    {
        var circa = PartialDate.Parse("1960", "circa");
        var later = PartialDate.Parse("1969");

        Assert.False(circa.IsDefinitelyBefore(later));
    }

    [Fact]
    public void Before_and_after_precisions_shift_the_interval()
    {
        var beforeMay1970 = PartialDate.Parse("1970-05", "before");
        var april1970 = PartialDate.Parse("1970-04");

        Assert.False(beforeMay1970.IsDefinitelyBefore(april1970));
        Assert.True(PartialDate.Parse("1970-03", "before").IsDefinitelyBefore(april1970));
        Assert.True(april1970.IsDefinitelyBefore(PartialDate.Parse("1970-04", "after")));
    }
}
