using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>
/// A musical identity: band, group, project, solo artist, duo or trio.
/// Descriptive fields (origin, formed/ended partial dates, biography)
/// entered in the owner-approved descriptive-fields step (2026-12-12);
/// all are optional.
/// </summary>
public sealed class Artist : CatalogEntity
{
    private Artist()
    {
    }

    private Artist(string name, DateTimeOffset createdAt)
        : base(createdAt)
    {
        Name = name;
    }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Optional ISO 3166-1 alpha-2 origin country code.</summary>
    public string? OriginCountryCode { get; private set; }

    public string? OriginCity { get; private set; }

    public PartialDate? FormedDate { get; private set; }

    public PartialDate? EndedDate { get; private set; }

    public string? Biography { get; private set; }

    /// <summary>
    /// True only on a definite inconsistency (Q6): the ended date is
    /// definitely before the formed date. A warning, never a save blocker.
    /// </summary>
    public bool HasDefiniteChronologyWarning =>
        FormedDate is not null && EndedDate is not null
        && EndedDate.IsDefinitelyBefore(FormedDate);

    public static Artist Create(
        string name,
        DateTimeOffset now,
        string? originCountryCode = null,
        string? originCity = null,
        PartialDate? formedDate = null,
        PartialDate? endedDate = null,
        string? biography = null)
    {
        var artist = new Artist(Guard.RequiredText(name, "Artist name"), now);
        artist.SetDescriptiveFields(
            originCountryCode, originCity, formedDate, endedDate, biography);
        return artist;
    }

    public void Rename(string name, DateTimeOffset now)
    {
        Name = Guard.RequiredText(name, "Artist name");
        Touch(now);
    }

    public void UpdateDescriptiveFields(
        string? originCountryCode,
        string? originCity,
        PartialDate? formedDate,
        PartialDate? endedDate,
        string? biography,
        DateTimeOffset now)
    {
        SetDescriptiveFields(
            originCountryCode, originCity, formedDate, endedDate, biography);
        Touch(now);
    }

    private void SetDescriptiveFields(
        string? originCountryCode,
        string? originCity,
        PartialDate? formedDate,
        PartialDate? endedDate,
        string? biography)
    {
        OriginCountryCode = DescriptiveText.OptionalCountryCode(
            originCountryCode, "Artist origin country code");
        OriginCity = DescriptiveText.OptionalShortText(originCity, "Artist origin city");
        FormedDate = formedDate;
        EndedDate = endedDate;
        Biography = DescriptiveText.OptionalLongText(biography, "Artist biography");
    }
}
