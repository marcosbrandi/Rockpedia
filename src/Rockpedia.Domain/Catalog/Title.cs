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

    public string Name { get; private set; } = string.Empty;

    /// <summary>
    /// Optional original release date of the work (Q6 partial date),
    /// distinct from any concrete Release edition date.
    /// </summary>
    public PartialDate? OriginalReleaseDate { get; private set; }

    public string? Description { get; private set; }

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
