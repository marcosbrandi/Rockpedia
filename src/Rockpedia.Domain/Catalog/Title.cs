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

    public static Title Create(Guid artistId, Guid titleTypeId, string name, DateTimeOffset now) =>
        new(
            Guard.RequiredId(artistId, "Artist id"),
            Guard.RequiredId(titleTypeId, "Title type id"),
            Guard.RequiredText(name, "Title name"),
            now);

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
