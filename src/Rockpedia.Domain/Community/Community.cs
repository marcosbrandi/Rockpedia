using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Community;

/// <summary>Private collection state of a Title for one user (owner
/// decision 2026-12-12: owned or wishlist).</summary>
public enum CollectionItemStatus
{
    Owned,
    Wishlist,
}

public static class CollectionItemStatusExtensions
{
    public static string ToStorageValue(this CollectionItemStatus status) => status switch
    {
        CollectionItemStatus.Owned => "owned",
        CollectionItemStatus.Wishlist => "wishlist",
        _ => throw new DomainException($"Unknown collection item status '{status}'."),
    };

    public static CollectionItemStatus ParseCollectionItemStatus(string value) =>
        value.Trim().ToLowerInvariant() switch
        {
            "owned" => CollectionItemStatus.Owned,
            "wishlist" => CollectionItemStatus.Wishlist,
            _ => throw new DomainException(
                $"Unknown collection item status '{value}'. Use 'owned' or 'wishlist'."),
        };
}

/// <summary>Comment moderation state. Hidden comments are visible only to
/// an Admin; the author keeps seeing that the comment exists.</summary>
public enum CommentModerationState
{
    Visible,
    Hidden,
    Removed,
}

public static class CommentModerationStateExtensions
{
    public static string ToStorageValue(this CommentModerationState state) => state switch
    {
        CommentModerationState.Visible => "visible",
        CommentModerationState.Hidden => "hidden",
        CommentModerationState.Removed => "removed",
        _ => throw new DomainException($"Unknown comment moderation state '{state}'."),
    };
}

/// <summary>What a comment is attached to (owner decision 2026-12-12:
/// Title, Artist and Song pages).</summary>
public enum CommentTargetType
{
    Title,
    Artist,
    Song,
}

public static class CommentTargetTypeExtensions
{
    public static string ToStorageValue(this CommentTargetType targetType) => targetType switch
    {
        CommentTargetType.Title => "title",
        CommentTargetType.Artist => "artist",
        CommentTargetType.Song => "song",
        _ => throw new DomainException($"Unknown comment target type '{targetType}'."),
    };

    public static CommentTargetType ParseCommentTargetType(string value) =>
        value.Trim().ToLowerInvariant() switch
        {
            "title" => CommentTargetType.Title,
            "artist" => CommentTargetType.Artist,
            "song" => CommentTargetType.Song,
            _ => throw new DomainException(
                $"Unknown comment target type '{value}'. Use 'title', 'artist' or 'song'."),
        };
}

/// <summary>
/// Minimal local user anchoring ratings, collection items and comments.
/// Identity itself belongs to Auth-Gateway: the local record is keyed by
/// the validated issuer + subject pair once login lands (no auto-link by
/// email, no parallel local login). Both are nullable until then so the
/// Development user can exist without an external identity.
/// </summary>
public sealed class LocalUser
{
    public const int DisplayNameMaxLength = 200;

    private LocalUser()
    {
    }

    private LocalUser(
        string? issuer, string? subject, string displayName, DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        Issuer = issuer;
        Subject = subject;
        DisplayName = displayName;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    /// <summary>OIDC issuer (<c>iss</c>) of the external identity, when known.</summary>
    public string? Issuer { get; private set; }

    /// <summary>OIDC subject (<c>sub</c>) of the external identity, when known.</summary>
    public string? Subject { get; private set; }

    public string DisplayName { get; private set; } = string.Empty;

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static LocalUser Create(
        string? issuer, string? subject, string displayName, DateTimeOffset now)
    {
        var normalizedIssuer = NormalizeOptional(issuer);
        var normalizedSubject = NormalizeOptional(subject);
        if ((normalizedIssuer is null) != (normalizedSubject is null))
        {
            throw new DomainException(
                "Issuer and subject must be provided together or not at all.");
        }

        var name = Guard.RequiredText(displayName, "Display name");
        if (name.Length > DisplayNameMaxLength)
        {
            throw new DomainException(
                $"Display name must be at most {DisplayNameMaxLength} characters.");
        }

        return new LocalUser(normalizedIssuer, normalizedSubject, name, now);
    }

    public void Rename(string displayName, DateTimeOffset now)
    {
        var name = Guard.RequiredText(displayName, "Display name");
        if (name.Length > DisplayNameMaxLength)
        {
            throw new DomainException(
                $"Display name must be at most {DisplayNameMaxLength} characters.");
        }

        DisplayName = name;
        UpdatedAt = now;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>
/// One user's current rating of one canonical Title. Scores are whole
/// numbers from 1 through 5. Removal soft-deletes the row so it remains
/// auditable; rating again restores the same user/Title row.
/// </summary>
public sealed class TitleRating
{
    public const decimal MinScore = 1m;
    public const decimal MaxScore = 5m;
    public const decimal ScoreStep = 1m;

    private TitleRating() { }

    private TitleRating(Guid userId, Guid titleId, decimal score, DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        UserId = userId;
        TitleId = titleId;
        Score = score;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid TitleId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointTitle(Guid titleId, DateTimeOffset now)
    {
        TitleId = Guard.RequiredId(titleId, "Title id");
        UpdatedAt = now;
    }

    public decimal Score { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static TitleRating Create(Guid userId, Guid titleId, decimal score, DateTimeOffset now) =>
        new(Guard.RequiredId(userId, "User id"), Guard.RequiredId(titleId, "Title id"), ValidateScore(score), now);

    public void ChangeScore(decimal score, DateTimeOffset now)
    {
        Score = ValidateScore(score);
        IsDeleted = false;
        UpdatedAt = now;
    }

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted) throw new DomainException("The rating is already removed.");
        IsDeleted = true;
        UpdatedAt = now;
    }

    public static decimal ValidateScore(decimal score)
    {
        if (score < MinScore || score > MaxScore || score % ScoreStep != 0m)
            throw new DomainException("Score must be a whole number between 1 and 5.");
        return score;
    }
}

/// <summary>
/// One user's current rating of one canonical Song. This is independent
/// from ratings of Titles that contain the Song.
/// </summary>
public sealed class SongRating
{
    public const decimal MinScore = 1m;
    public const decimal MaxScore = 5m;
    public const decimal ScoreStep = 1m;

    private SongRating() { }

    private SongRating(Guid userId, Guid songId, decimal score, DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        UserId = userId;
        SongId = songId;
        Score = score;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid SongId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointSong(Guid songId, DateTimeOffset now)
    {
        SongId = Guard.RequiredId(songId, "Song id");
        UpdatedAt = now;
    }

    public decimal Score { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static SongRating Create(Guid userId, Guid songId, decimal score, DateTimeOffset now) =>
        new(Guard.RequiredId(userId, "User id"), Guard.RequiredId(songId, "Song id"), ValidateScore(score), now);

    public void ChangeScore(decimal score, DateTimeOffset now)
    {
        Score = ValidateScore(score);
        IsDeleted = false;
        UpdatedAt = now;
    }

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted) throw new DomainException("The rating is already removed.");
        IsDeleted = true;
        UpdatedAt = now;
    }

    public static decimal ValidateScore(decimal score)
    {
        if (score < MinScore || score > MaxScore || score % ScoreStep != 0m)
            throw new DomainException("Score must be a whole number between 1 and 5.");
        return score;
    }
}

/// <summary>
/// One Title in one user's private collection (owner decision
/// 2026-12-12: owned/wishlist plus an optional personal note). Only the
/// owner reads it; removing soft-deletes the row.
/// </summary>
public sealed class CollectionItem
{
    public const int PersonalNoteMaxLength = 1000;

    private CollectionItem()
    {
    }

    private CollectionItem(
        Guid userId,
        Guid titleId,
        CollectionItemStatus status,
        string? personalNote,
        DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        UserId = userId;
        TitleId = titleId;
        Status = status;
        PersonalNote = personalNote;
        AddedAt = createdAt;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public Guid TitleId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointTitle(Guid titleId, DateTimeOffset now)
    {
        TitleId = Guard.RequiredId(titleId, "Title id");
        UpdatedAt = now;
    }

    public CollectionItemStatus Status { get; private set; }

    public string? PersonalNote { get; private set; }

    /// <summary>When the item first entered the collection; preserved when
    /// a removed item is added again.</summary>
    public DateTimeOffset AddedAt { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static CollectionItem Create(
        Guid userId,
        Guid titleId,
        CollectionItemStatus status,
        string? personalNote,
        DateTimeOffset now) =>
        new(
            Guard.RequiredId(userId, "User id"),
            Guard.RequiredId(titleId, "Title id"),
            status,
            NormalizeNote(personalNote),
            now);

    public void Update(
        CollectionItemStatus status, string? personalNote, DateTimeOffset now)
    {
        Status = status;
        PersonalNote = NormalizeNote(personalNote);
        IsDeleted = false;
        UpdatedAt = now;
    }

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The collection item is already removed.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    private static string? NormalizeNote(string? personalNote)
    {
        if (string.IsNullOrWhiteSpace(personalNote))
        {
            return null;
        }

        var note = personalNote.Trim();
        if (note.Length > PersonalNoteMaxLength)
        {
            throw new DomainException(
                $"Personal note must be at most {PersonalNoteMaxLength} characters.");
        }

        return note;
    }
}

/// <summary>
/// A user comment on a Title, Artist or Song page. Exactly one target
/// foreign key is set, enforced in the domain and by a database check
/// constraint, so every target keeps real referential integrity. The
/// author edits and deletes their own comments; an Admin hides, unhides
/// and deletes any comment (moderation). Deletion is a soft-delete.
/// </summary>
public sealed class Comment
{
    public const int BodyMaxLength = 2000;

    private Comment()
    {
    }

    private Comment(
        Guid authorUserId,
        Guid? titleId,
        Guid? artistId,
        Guid? songId,
        string body,
        DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        AuthorUserId = authorUserId;
        TitleId = titleId;
        ArtistId = artistId;
        SongId = songId;
        Body = body;
        ModerationState = CommentModerationState.Visible;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid AuthorUserId { get; private set; }

    public Guid? TitleId { get; private set; }

    public Guid? ArtistId { get; private set; }

    public Guid? SongId { get; private set; }

    public string Body { get; private set; } = string.Empty;

    public CommentModerationState ModerationState { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Set when the author edits the body; null while untouched.</summary>
    public DateTimeOffset? EditedAt { get; private set; }

    public CommentTargetType TargetType =>
        TitleId is not null
            ? CommentTargetType.Title
            : ArtistId is not null
                ? CommentTargetType.Artist
                : CommentTargetType.Song;

    public Guid TargetId => TitleId ?? ArtistId ?? SongId ?? Guid.Empty;

    /// <summary>Record merge repointing; the target kind never changes.</summary>
    public void RepointTarget(Guid targetId, DateTimeOffset now)
    {
        Guard.RequiredId(targetId, "Comment target id");
        if (TitleId is not null) { TitleId = targetId; }
        else if (ArtistId is not null) { ArtistId = targetId; }
        else { SongId = targetId; }
        UpdatedAt = now;
    }

    public static Comment Create(
        Guid authorUserId,
        CommentTargetType targetType,
        Guid targetId,
        string body,
        DateTimeOffset now)
    {
        Guard.RequiredId(authorUserId, "Author user id");
        Guard.RequiredId(targetId, "Comment target id");
        return new Comment(
            authorUserId,
            targetType == CommentTargetType.Title ? targetId : null,
            targetType == CommentTargetType.Artist ? targetId : null,
            targetType == CommentTargetType.Song ? targetId : null,
            NormalizeBody(body),
            now);
    }

    public void Edit(string body, DateTimeOffset now)
    {
        EnsureNotDeleted(nameof(Edit));
        Body = NormalizeBody(body);
        EditedAt = now;
        UpdatedAt = now;
    }

    public void Hide(DateTimeOffset now)
    {
        EnsureNotDeleted(nameof(Hide));
        if (ModerationState == CommentModerationState.Hidden)
        {
            throw new DomainException("The comment is already hidden.");
        }

        ModerationState = CommentModerationState.Hidden;
        UpdatedAt = now;
    }

    public void Unhide(DateTimeOffset now)
    {
        EnsureNotDeleted(nameof(Unhide));
        if (ModerationState == CommentModerationState.Visible)
        {
            throw new DomainException("The comment is already visible.");
        }

        ModerationState = CommentModerationState.Visible;
        UpdatedAt = now;
    }

    /// <summary>Moderator removal is distinct from author deletion. The row
    /// remains present so reports, history and the author's occupied slot
    /// are preserved.</summary>
    public void Remove(DateTimeOffset now)
    {
        EnsureNotDeleted(nameof(Remove));
        if (ModerationState == CommentModerationState.Removed)
        {
            throw new DomainException("The comment is already removed by moderation.");
        }

        ModerationState = CommentModerationState.Removed;
        UpdatedAt = now;
    }

    /// <summary>Author deletion is a separate lifecycle fact and never
    /// represents a moderator removal.</summary>
    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The comment is already deleted by its author.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    private static string NormalizeBody(string body)
    {
        var value = Guard.RequiredText(body, "Comment body");
        if (value.Length > BodyMaxLength)
        {
            throw new DomainException(
                $"Comment body must be at most {BodyMaxLength} characters.");
        }

        return value;
    }

    private void EnsureNotDeleted(string operation)
    {
        if (IsDeleted)
        {
            throw new DomainException($"A deleted comment cannot perform {operation}.");
        }
    }
}
