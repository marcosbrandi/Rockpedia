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
