using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>
/// A human being in the catalog, distinct from an Artist identity.
/// The required birth name and the optional one-to-one link to an
/// individual Artist (step 3.1), plus the optional descriptive fields
/// approved on 2026-12-12: birth/death partial dates and places and a
/// biography. There is no stored is-living flag; it derives from the
/// absence or presence of a death date.
/// </summary>
public sealed class Person : CatalogEntity
{
    public const int BirthNameMaxLength = 200;

    private Person()
    {
    }

    private Person(string birthName, Guid? artistId, DateTimeOffset createdAt)
        : base(createdAt)
    {
        BirthName = birthName;
        ArtistId = artistId;
    }

    public string BirthName { get; private set; } = string.Empty;

    /// <summary>
    /// Optional link asserting "this human is this solo act" (step 3.1).
    /// One-to-one in both directions among live rows; linking never merges
    /// identities and renaming either side never touches the other.
    /// </summary>
    public Guid? ArtistId { get; private set; }

    public PartialDate? BirthDate { get; private set; }

    public string? BirthPlace { get; private set; }

    public PartialDate? DeathDate { get; private set; }

    public string? DeathPlace { get; private set; }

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
    /// True only on a definite inconsistency (Q6): the death date is
    /// definitely before the birth date. A warning, never a save blocker.
    /// </summary>
    public bool HasDefiniteChronologyWarning =>
        BirthDate is not null && DeathDate is not null
        && DeathDate.IsDefinitelyBefore(BirthDate);

    public static Person Create(
        string birthName,
        Guid? artistId,
        DateTimeOffset now,
        PartialDate? birthDate = null,
        string? birthPlace = null,
        PartialDate? deathDate = null,
        string? deathPlace = null,
        string? biography = null)
    {
        var person = new Person(
            RequireBirthName(birthName),
            artistId is null ? null : Guard.RequiredId(artistId.Value, "Artist id"),
            now);
        person.SetDescriptiveFields(
            birthDate, birthPlace, deathDate, deathPlace, biography);
        return person;
    }

    public void UpdateDescriptiveFields(
        PartialDate? birthDate,
        string? birthPlace,
        PartialDate? deathDate,
        string? deathPlace,
        string? biography,
        DateTimeOffset now)
    {
        SetDescriptiveFields(birthDate, birthPlace, deathDate, deathPlace, biography);
        Touch(now);
    }

    private void SetDescriptiveFields(
        PartialDate? birthDate,
        string? birthPlace,
        PartialDate? deathDate,
        string? deathPlace,
        string? biography)
    {
        BirthDate = birthDate;
        BirthPlace = DescriptiveText.OptionalShortText(birthPlace, "Person birth place");
        DeathDate = deathDate;
        DeathPlace = DescriptiveText.OptionalShortText(deathPlace, "Person death place");
        Biography = DescriptiveText.OptionalLongText(biography, "Person biography");
    }

    public void Rename(string birthName, DateTimeOffset now)
    {
        BirthName = RequireBirthName(birthName);
        Touch(now);
    }

    public void LinkArtist(Guid artistId, DateTimeOffset now)
    {
        if (ArtistId is not null)
        {
            throw new DomainException(
                "The person is already linked to an artist; unlink or replace first.");
        }

        ArtistId = Guard.RequiredId(artistId, "Artist id");
        Touch(now);
    }

    public void UnlinkArtist(DateTimeOffset now)
    {
        if (ArtistId is null)
        {
            throw new DomainException("The person is not linked to an artist.");
        }

        ArtistId = null;
        Touch(now);
    }

    /// <summary>Atomic unlink-plus-link; never a merge of identities (step 3.1).</summary>
    public void ReplaceArtistLink(Guid artistId, DateTimeOffset now)
    {
        ArtistId = Guard.RequiredId(artistId, "Artist id");
        Touch(now);
    }

    private static string RequireBirthName(string birthName)
    {
        var value = NameNormalization.CollapseWhitespace(
            Guard.RequiredText(birthName, "Person birth name"));
        if (value.Length > BirthNameMaxLength)
        {
            throw new DomainException(
                $"Person birth name must be at most {BirthNameMaxLength} characters.");
        }

        return value;
    }
}
