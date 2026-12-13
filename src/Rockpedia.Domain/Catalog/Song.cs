using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>
/// The canonical musical composition. A specific captured performance is a
/// Recording and a variant of it a RecordingVersion. The optional
/// description entered in the descriptive-fields step (2026-12-12).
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

    public string? Description { get; private set; }

    public static Song Create(
        string name, DateTimeOffset now, string? description = null)
    {
        var song = new Song(Guard.RequiredText(name, "Song name"), now);
        song.Description = DescriptiveText.OptionalLongText(
            description, "Song description");
        return song;
    }

    public void Rename(string name, DateTimeOffset now)
    {
        Name = Guard.RequiredText(name, "Song name");
        Touch(now);
    }

    public void UpdateDescriptiveFields(string? description, DateTimeOffset now)
    {
        Description = DescriptiveText.OptionalLongText(
            description, "Song description");
        Touch(now);
    }
}
