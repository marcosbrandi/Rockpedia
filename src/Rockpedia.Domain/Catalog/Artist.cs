using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>
/// A musical identity: band, group, project, solo artist, duo or trio.
/// Descriptive fields (origin, formed/ended partial dates, biography)
/// entered in the owner-approved descriptive-fields step (2026-12-12);
/// all are optional.
/// </summary>
public enum ArtistType { Band, SoloArtist, Project }

public static class ArtistTypeExtensions
{
    public static string ToStorageValue(this ArtistType type) => type switch
    {
        ArtistType.Band => "band",
        ArtistType.SoloArtist => "solo_artist",
        ArtistType.Project => "project",
        _ => throw new DomainException("Unknown artist type."),
    };
    public static ArtistType Parse(string value) => value switch
    {
        "band" => ArtistType.Band,
        "solo_artist" => ArtistType.SoloArtist,
        "project" => ArtistType.Project,
        _ => throw new DomainException("Unknown artist type."),
    };
}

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

    public ArtistType Type { get; private set; } = ArtistType.Band;

    /// <summary>Optional ISO 3166-1 alpha-2 origin country code.</summary>
    public string? OriginCountryCode { get; private set; }

    public string? OriginCity { get; private set; }

    public PartialDate? FormedDate { get; private set; }

    public PartialDate? EndedDate { get; private set; }

    public string? Biography { get; private set; }

    /// <summary>Survivor this record was merged into (P1-C), if any. The
    /// merged record is soft-deleted and its id redirects to the survivor;
    /// merging is not automatically reversible in V1.</summary>
    public Guid? MergedIntoId { get; private set; }

    public override bool IsMerged => MergedIntoId is not null;

    public void MarkMergedInto(Guid survivorId, DateTimeOffset now)
    {
        if (survivorId == Id)
        {
            throw new DomainException("A record cannot be merged into itself.");
        }

        MergedIntoId = Guard.RequiredId(survivorId, "Survivor id");
        SoftDelete(now);
    }

    /// <summary>Chain maintenance: when the survivor itself merges into a
    /// new survivor, earlier redirects follow it.</summary>
    public void RepointMergedInto(Guid survivorId, DateTimeOffset now)
    {
        if (MergedIntoId is null)
        {
            throw new DomainException("The record is not merged.");
        }

        MergedIntoId = Guard.RequiredId(survivorId, "Survivor id");
        Touch(now);
    }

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
        string? biography = null,
        ArtistType type = ArtistType.Band)
    {
        var artist = new Artist(Guard.RequiredText(name, "Artist name"), now);
        artist.Type = type;
        artist.SetDescriptiveFields(
            originCountryCode, originCity, formedDate, endedDate, biography);
        return artist;
    }

    public void Rename(string name, DateTimeOffset now)
    {
        Name = Guard.RequiredText(name, "Artist name");
        Touch(now);
    }

    public void ChangeType(ArtistType type, DateTimeOffset now)
    {
        Type = type;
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
