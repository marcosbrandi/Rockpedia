using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Tests.Catalog;

public sealed class ReleaseRecordingTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 12, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Recording_starts_as_draft_with_optional_display_name()
    {
        var songId = Guid.CreateVersion7();
        var recording = Recording.Create(songId, "  Studio   take ", Now);

        Assert.Equal(songId, recording.SongId);
        Assert.Equal("Studio take", recording.DisplayName);
        Assert.Equal(CatalogStatus.Draft, recording.Status);

        recording.Rename(null, Now);
        Assert.Null(recording.DisplayName);
    }

    [Fact]
    public void Default_recording_version_is_original_and_marked_default()
    {
        var recordingId = Guid.CreateVersion7();
        var version = RecordingVersion.CreateDefault(recordingId, Now);

        Assert.True(version.IsDefault);
        Assert.Equal("original", version.Kind);
        Assert.Equal("Original", version.Name);
    }

    [Fact]
    public void Recording_version_kind_round_trips_through_storage_values()
    {
        Assert.Equal(
            RecordingVersionKind.Remaster,
            RecordingVersionKindExtensions.ParseKind("remaster"));
        Assert.Throws<DomainException>(
            () => RecordingVersionKindExtensions.ParseKind("live"));
    }

    [Fact]
    public void Release_format_seed_names_documented_formats()
    {
        Assert.Equal(
            ["lp", "cd", "cassette", "sp", "digital", "other"],
            ReleaseFormat.Seeds.Select(seed => seed.Code).ToArray());
    }

    [Fact]
    public void Release_format_code_must_be_snake_case()
    {
        Assert.Throws<DomainException>(
            () => ReleaseFormat.Create("Vinyl LP", "Vinyl", 1, Now));
        var format = ReleaseFormat.Create(" Mini_CD ", "Mini CD", 7, Now);
        Assert.Equal("mini_cd", format.Code);
    }

    [Fact]
    public void Release_country_code_is_normalized_to_uppercase_alpha2()
    {
        var release = Release.Create(
            "Japanese edition", PartialDate.Parse("1970"), " jp ", Now);
        Assert.Equal("JP", release.CountryCode);
        Assert.Equal("1970", release.ReleaseDate!.Value);

        Assert.Throws<DomainException>(
            () => Release.Create(null, null, "Japan", Now));
        Assert.Throws<DomainException>(
            () => Release.Create(null, null, "J1", Now));
    }

    [Fact]
    public void Track_position_must_be_positive()
    {
        Assert.Throws<DomainException>(() => Track.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
            Guid.CreateVersion7(), 0, Now));
    }

    [Fact]
    public void Pure_associations_carry_optional_display_position()
    {
        var recordingArtist = RecordingArtist.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(), 1, Now);
        Assert.Equal(1, recordingArtist.DisplayPosition);
        Assert.Throws<DomainException>(() => TrackArtist.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(), 0, Now));
    }

    [Fact]
    public void Recording_credit_is_independent_credit_row()
    {
        var recordingId = Guid.CreateVersion7();
        var credit = RecordingCredit.Create(
            recordingId, Guid.CreateVersion7(), Guid.CreateVersion7(),
            "Ozzy", null, 1, Now);

        Assert.Equal(recordingId, credit.RecordingId);
        Assert.Equal(string.Empty, credit.NormalizedCreditDetail);
        Assert.False(credit.IsDeleted);
    }
}
