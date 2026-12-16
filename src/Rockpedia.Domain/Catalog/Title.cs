using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>
/// The canonical catalog work. A Title belongs to exactly one Artist
/// (owner decision 2026-12-11); a collaboration is represented through one
/// collaboration/project Artist identity, never multiple owning Artists.
/// </summary>
public sealed class Title : CatalogEntity
{
    private Title()
    {
    }

    private Title(Guid artistId, Guid titleTypeId, string name, DateTimeOffset createdAt)
        : base(createdAt)
    {
        ArtistId = artistId;
        TitleTypeId = titleTypeId;
        Name = name;
    }

    public Guid ArtistId { get; private set; }

    public Guid TitleTypeId { get; private set; }

    /// <summary>Optional explicit formation association (PC-05); never inferred from template selection.</summary>
    public Guid? LineUpId { get; private set; }

    public void AssignLineUp(Guid lineUpId, Guid lineUpArtistId, DateTimeOffset now)
    {
        if (ArtistId != Guard.RequiredId(lineUpArtistId, "Line-up artist id"))
            throw new DomainException("The Line-up must belong to the same Artist as the Title.");
        LineUpId = Guard.RequiredId(lineUpId, "Line-up id");
        Touch(now);
    }

    public void ClearLineUp(DateTimeOffset now)
    {
        LineUpId = null;
        Touch(now);
    }

    public string Name { get; private set; } = string.Empty;

    /// <summary>
    /// Optional original release date of the work (Q6 partial date),
    /// distinct from any concrete Release edition date.
    /// </summary>
    public PartialDate? OriginalReleaseDate { get; private set; }

    public string? Description { get; private set; }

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

    /// <summary>Record merge: repoints the owning Artist to the survivor.</summary>
    public void RepointArtist(Guid artistId, DateTimeOffset now)
    {
        ArtistId = Guard.RequiredId(artistId, "Artist id");
        Touch(now);
    }

    public static Title Create(
        Guid artistId,
        Guid titleTypeId,
        string name,
        DateTimeOffset now,
        PartialDate? originalReleaseDate = null,
        string? description = null)
    {
        var title = new Title(
            Guard.RequiredId(artistId, "Artist id"),
            Guard.RequiredId(titleTypeId, "Title type id"),
            Guard.RequiredText(name, "Title name"),
            now);
        title.SetDescriptiveFields(originalReleaseDate, description);
        return title;
    }

    public void UpdateDescriptiveFields(
        PartialDate? originalReleaseDate, string? description, DateTimeOffset now)
    {
        SetDescriptiveFields(originalReleaseDate, description);
        Touch(now);
    }

    private void SetDescriptiveFields(
        PartialDate? originalReleaseDate, string? description)
    {
        OriginalReleaseDate = originalReleaseDate;
        Description = DescriptiveText.OptionalLongText(
            description, "Title description");
    }

    public void Rename(string name, DateTimeOffset now)
    {
        Name = Guard.RequiredText(name, "Title name");
        Touch(now);
    }

    public void ChangeTitleType(Guid titleTypeId, DateTimeOffset now)
    {
        TitleTypeId = Guard.RequiredId(titleTypeId, "Title type id");
        Touch(now);
    }
}
