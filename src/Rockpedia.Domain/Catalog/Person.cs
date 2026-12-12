using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>
/// A human being in the catalog, distinct from an Artist identity.
/// Structural fields only in this slice (owner answer 2026-12-12): the
/// required birth name and the optional one-to-one link to an individual
/// Artist (step 3.1). Descriptive fields (birth/death dates and places,
/// biography summary) enter in a future step and are not forgotten.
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

    public static Person Create(string birthName, Guid? artistId, DateTimeOffset now) =>
        new(
            RequireBirthName(birthName),
            artistId is null ? null : Guard.RequiredId(artistId.Value, "Artist id"),
            now);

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
