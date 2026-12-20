using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>
/// General bibliographic association between a reusable Source and one
/// top-level catalog entity. This is deliberately distinct from Evidence,
/// which documents a specific domain fact or relationship.
/// </summary>
public sealed class CatalogReference
{
    public const int NoteMaxLength = 1000;
    public const int LocatorMaxLength = 200;

    private CatalogReference() { }

    private CatalogReference(
        Guid sourceId, Guid? artistId, Guid? personId, Guid? titleId, Guid? songId,
        string? note, string? locator, DateTimeOffset now)
    {
        Id = Guid.CreateVersion7();
        SourceId = sourceId;
        ArtistId = artistId;
        PersonId = personId;
        TitleId = titleId;
        SongId = songId;
        Note = Normalize(note, "Reference note", NoteMaxLength);
        Locator = Normalize(locator, "Source locator", LocatorMaxLength);
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid Id { get; private set; }
    public Guid SourceId { get; private set; }
    public Guid? ArtistId { get; private set; }
    public Guid? PersonId { get; private set; }
    public Guid? TitleId { get; private set; }
    public Guid? SongId { get; private set; }
    public string? Note { get; private set; }
    public string? Locator { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public string TargetType =>
        ArtistId is not null ? "artist" :
        PersonId is not null ? "person" :
        TitleId is not null ? "title" :
        SongId is not null ? "song" :
        throw new DomainException("Catalog reference has no target.");

    public Guid TargetId =>
        ArtistId ?? PersonId ?? TitleId ?? SongId ??
        throw new DomainException("Catalog reference has no target.");

    public static CatalogReference Create(
        Guid sourceId, string targetType, Guid targetId,
        string? note, string? locator, DateTimeOffset now)
    {
        var id = Guard.RequiredId(targetId, "Target id");
        return targetType.Trim().ToLowerInvariant() switch
        {
            "artist" => new(Guard.RequiredId(sourceId, "Source id"), id, null, null, null, note, locator, now),
            "person" => new(Guard.RequiredId(sourceId, "Source id"), null, id, null, null, note, locator, now),
            "title" => new(Guard.RequiredId(sourceId, "Source id"), null, null, id, null, note, locator, now),
            "song" => new(Guard.RequiredId(sourceId, "Source id"), null, null, null, id, note, locator, now),
            _ => throw new DomainException("Target type must be artist, person, title or song."),
        };
    }

    public void Update(string? note, string? locator, DateTimeOffset now)
    {
        if (IsDeleted) throw new DomainException("A deleted reference cannot be updated.");
        Note = Normalize(note, "Reference note", NoteMaxLength);
        Locator = Normalize(locator, "Source locator", LocatorMaxLength);
        UpdatedAt = now;
    }

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted) throw new DomainException("The reference is already soft-deleted.");
        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted) throw new DomainException("The reference is not soft-deleted.");
        IsDeleted = false;
        UpdatedAt = now;
    }

    private static string? Normalize(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var normalized = value.Trim();
        if (normalized.Length > maxLength)
            throw new DomainException($"{field} must be at most {maxLength} characters.");
        return normalized;
    }
}
