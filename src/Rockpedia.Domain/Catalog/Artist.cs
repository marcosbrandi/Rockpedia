using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>
/// A musical identity: band, group, project, solo artist, duo or trio.
/// Structural fields only in slice 2; descriptive fields enter in their
/// own later step (slice-2 owner answer 1).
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

    public static Artist Create(string name, DateTimeOffset now) =>
        new(Guard.RequiredText(name, "Artist name"), now);

    public void Rename(string name, DateTimeOffset now)
    {
        Name = Guard.RequiredText(name, "Artist name");
        Touch(now);
    }
}
