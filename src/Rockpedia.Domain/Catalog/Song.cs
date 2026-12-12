using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>
/// The canonical musical composition. A specific captured performance is a
/// Recording and a variant of it a RecordingVersion; both enter in later
/// slices, not slice 2.
/// </summary>
public sealed class Song : CatalogEntity
{
    private Song()
    {
    }

    private Song(string name, DateTimeOffset createdAt)
        : base(createdAt)
    {
        Name = name;
    }

    public string Name { get; private set; } = string.Empty;

    public static Song Create(string name, DateTimeOffset now) =>
        new(Guard.RequiredText(name, "Song name"), now);

    public void Rename(string name, DateTimeOffset now)
    {
        Name = Guard.RequiredText(name, "Song name");
        Touch(now);
    }
}
