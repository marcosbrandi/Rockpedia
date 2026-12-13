using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Tests.Catalog;

/// <summary>
/// Owner-approved descriptive fields (2026-12-12): all optional, blank
/// becomes null, lengths validated, Q6 chronology warns and never blocks.
/// </summary>
public sealed class DescriptiveFieldTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Artist_descriptive_fields_are_optional_and_normalized()
    {
        var artist = Artist.Create(
            "Black Sabbath", Now,
            originCountryCode: " gb ",
            originCity: "  Birmingham  ",
            formedDate: PartialDate.Parse("1968"),
            biography: "  Formed in Birmingham.\n\nSecond paragraph.  ");

        Assert.Equal("GB", artist.OriginCountryCode);
        Assert.Equal("Birmingham", artist.OriginCity);
        Assert.Equal("1968", artist.FormedDate!.Value);
        Assert.Null(artist.EndedDate);
        Assert.Equal(
            "Formed in Birmingham.\n\nSecond paragraph.", artist.Biography);
        Assert.False(artist.HasDefiniteChronologyWarning);
    }

    [Fact]
    public void Artist_ended_before_formed_warns_but_never_blocks()
    {
        var artist = Artist.Create(
            "Example", Now,
            formedDate: PartialDate.Parse("1975"),
            endedDate: PartialDate.Parse("1968"));

        Assert.True(artist.HasDefiniteChronologyWarning);

        artist.UpdateDescriptiveFields(
            null, "   ", null, null, "   ", Now);
        Assert.Null(artist.OriginCity);
        Assert.Null(artist.Biography);
        Assert.False(artist.HasDefiniteChronologyWarning);
    }

    [Fact]
    public void Artist_rejects_invalid_country_code_and_long_biography()
    {
        Assert.Throws<DomainException>(() =>
            Artist.Create("Example", Now, originCountryCode: "GBR"));
        Assert.Throws<DomainException>(() =>
            Artist.Create(
                "Example", Now,
                biography: new string('x', DescriptiveText.LongTextMaxLength + 1)));
    }

    [Fact]
    public void Person_death_before_birth_warns_but_never_blocks()
    {
        var person = Person.Create(
            "Example Person", null, Now,
            birthDate: PartialDate.Parse("1950-01-01"),
            birthPlace: " London ",
            deathDate: PartialDate.Parse("1949"),
            deathPlace: "Paris",
            biography: "A biography.");

        Assert.True(person.HasDefiniteChronologyWarning);
        Assert.Equal("London", person.BirthPlace);
        Assert.Equal("Paris", person.DeathPlace);
    }

    [Fact]
    public void Title_and_song_descriptions_are_optional()
    {
        var title = Title.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(), "Album", Now,
            originalReleaseDate: PartialDate.Parse("1970-02-13"),
            description: " Debut. ");
        var song = Song.Create("Song", Now);

        Assert.Equal("1970-02-13", title.OriginalReleaseDate!.Value);
        Assert.Equal("Debut.", title.Description);
        Assert.Null(song.Description);

        song.UpdateDescriptiveFields("  ", Now);
        Assert.Null(song.Description);
    }

    [Fact]
    public void Release_label_catalog_and_barcode_are_validated()
    {
        var release = Release.Create(
            "Original pressing", null, "GB", Now,
            recordLabel: " Vertigo ",
            catalogNumber: "VO 6",
            barcode: "04228263362-5");

        Assert.Equal("Vertigo", release.RecordLabel);
        Assert.Equal("VO 6", release.CatalogNumber);
        Assert.Equal("04228263362-5", release.Barcode);
        Assert.Throws<DomainException>(() =>
            Release.Create(null, null, null, Now, barcode: "not a barcode!"));
        Assert.Throws<DomainException>(() =>
            Release.Create(
                null, null, null, Now,
                catalogNumber: new string('x', Release.CatalogNumberMaxLength + 1)));
    }

    [Fact]
    public void Recording_date_and_location_are_optional()
    {
        var recording = Recording.Create(
            Guid.CreateVersion7(), null, Now,
            recordingDate: PartialDate.Parse("1969-11", "circa"),
            recordingLocation: " Regent Sound, London ");

        Assert.Equal("1969-11", recording.RecordingDate!.Value);
        Assert.Equal(
            PartialDatePrecision.Circa, recording.RecordingDate.Precision);
        Assert.Equal("Regent Sound, London", recording.RecordingLocation);
    }

    [Fact]
    public void Genre_description_is_length_validated()
    {
        var genre = Genre.Create("Example", null, "  A genre. ", 0, Now);
        Assert.Equal("A genre.", genre.Description);
        Assert.Throws<DomainException>(() =>
            Genre.Create(
                "Example", null,
                new string('x', Genre.DescriptionMaxLength + 1), 0, Now));
    }
}
