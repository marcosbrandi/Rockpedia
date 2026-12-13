using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>
/// Title-level membership of a Song, carrying the required default/initial
/// position of that Song in the Title. It exists independently of any
/// Release, is not a Release tracklist, and has no lifecycle of its own
/// (slice-2 owner answer 5). Uniqueness of (Title, Song) and of
/// (Title, DefaultPosition) is enforced by persistence and use cases
/// (Q3/Q4); this entity enforces the position's own shape.
/// </summary>
public sealed class TitleSong
{
    private TitleSong()
    {
    }

    private TitleSong(Guid titleId, Guid songId, int defaultPosition, DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        TitleId = titleId;
        SongId = songId;
        DefaultPosition = defaultPosition;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid TitleId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointTitle(Guid titleId, DateTimeOffset now)
    {
        TitleId = Guard.RequiredId(titleId, "Title id");
        UpdatedAt = now;
    }

    public Guid SongId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointSong(Guid songId, DateTimeOffset now)
    {
        SongId = Guard.RequiredId(songId, "Song id");
        UpdatedAt = now;
    }

    /// <summary>Required position, unique within the Title; gaps are permitted (Q3).</summary>
    public int DefaultPosition { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static TitleSong Create(Guid titleId, Guid songId, int defaultPosition, DateTimeOffset now) =>
        new(
            Guard.RequiredId(titleId, "Title id"),
            Guard.RequiredId(songId, "Song id"),
            RequirePositivePosition(defaultPosition),
            now);

    public void ChangeDefaultPosition(int defaultPosition, DateTimeOffset now)
    {
        DefaultPosition = RequirePositivePosition(defaultPosition);
        UpdatedAt = now;
    }

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The title song is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The title song is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }

    private static int RequirePositivePosition(int position)
    {
        if (position <= 0)
        {
            throw new DomainException("Title song default position must be greater than zero.");
        }

        return position;
    }
}
