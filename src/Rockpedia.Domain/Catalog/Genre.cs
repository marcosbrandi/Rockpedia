using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>Genre alias kinds (step 3.3).</summary>
public enum GenreAliasType
{
    Synonym,
    Abbreviation,
    ExpandedForm,
    FormerName,
    Other,
}

public static class GenreAliasTypeExtensions
{
    public static string ToStorageValue(this GenreAliasType aliasType) => aliasType switch
    {
        GenreAliasType.Synonym => "synonym",
        GenreAliasType.Abbreviation => "abbreviation",
        GenreAliasType.ExpandedForm => "expanded_form",
        GenreAliasType.FormerName => "former_name",
        GenreAliasType.Other => "other",
        _ => throw new DomainException($"Unknown genre alias type '{aliasType}'."),
    };

    public static GenreAliasType ParseGenreAliasType(string value) =>
        value.Trim().ToLowerInvariant() switch
        {
            "synonym" => GenreAliasType.Synonym,
            "abbreviation" => GenreAliasType.Abbreviation,
            "expanded_form" => GenreAliasType.ExpandedForm,
            "former_name" => GenreAliasType.FormerName,
            "other" => GenreAliasType.Other,
            _ => throw new DomainException($"Unknown genre alias type '{value}'."),
        };
}

/// <summary>One seed entry for the administered Genre catalog (step 3.3).
/// A null parent name marks a root genre.</summary>
public sealed record GenreSeed(string CanonicalName, string? ParentCanonicalName);

/// <summary>
/// Administered genre catalog (step 3.3): flat with an optional parent,
/// maximum depth two (root plus subgenre), stable slug unchanged by
/// renames, and deactivate/reactivate instead of physical delete while
/// referenced. Classic Rock, Hard Rock and Heavy Metal are overlapping
/// roots expressed by multi-tagging, not hierarchy. There is no direct
/// ArtistGenre (derived from Published Titles) and no RecordingGenre.
/// </summary>
public sealed class Genre
{
    public const int DescriptionMaxLength = DescriptiveText.LongTextMaxLength;

    private Genre()
    {
    }

    private Genre(
        string canonicalName,
        Guid? parentGenreId,
        string? description,
        int displayOrder,
        DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        CanonicalName = canonicalName;
        NormalizedCanonicalName = NameNormalization.Normalize(canonicalName);
        Slug = Slugify(canonicalName);
        ParentGenreId = parentGenreId;
        Description = description;
        DisplayOrder = displayOrder;
        IsActive = true;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public string CanonicalName { get; private set; } = string.Empty;

    /// <summary>Q7-normalized canonical name; unique among live Genres.</summary>
    public string NormalizedCanonicalName { get; private set; } = string.Empty;

    /// <summary>Stable slug; a rename never changes it (step 3.3).</summary>
    public string Slug { get; private set; } = string.Empty;

    /// <summary>Optional parent; the parent must itself be a root (depth two).</summary>
    public Guid? ParentGenreId { get; private set; }

    public string? Description { get; private set; }

    public int DisplayOrder { get; private set; }

    public bool IsActive { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Seed taxonomy (step 3.3): twelve roots plus the named
    /// metal/progressive/alternative/punk subgenres. Hard Rock starts
    /// without children; blues-based hard rock is multi-tagging.</summary>
    public static IReadOnlyList<GenreSeed> Seeds { get; } =
    [
        new("Classic Rock", null),
        new("Hard Rock", null),
        new("Heavy Metal", null),
        new("Progressive Rock", null),
        new("Blues Rock", null),
        new("Folk Rock", null),
        new("Psychedelic Rock", null),
        new("Southern Rock", null),
        new("Glam Rock", null),
        new("Punk Rock", null),
        new("Alternative Rock", null),
        new("Arena Rock", null),
        new("NWOBHM", "Heavy Metal"),
        new("Thrash Metal", "Heavy Metal"),
        new("Speed Metal", "Heavy Metal"),
        new("Death Metal", "Heavy Metal"),
        new("Black Metal", "Heavy Metal"),
        new("Doom Metal", "Heavy Metal"),
        new("Power Metal", "Heavy Metal"),
        new("Progressive Metal", "Heavy Metal"),
        new("Symphonic Metal", "Heavy Metal"),
        new("Folk Metal", "Heavy Metal"),
        new("Groove Metal", "Heavy Metal"),
        new("Metalcore", "Heavy Metal"),
        new("Nu Metal", "Heavy Metal"),
        new("Glam Metal", "Heavy Metal"),
        new("Symphonic Prog", "Progressive Rock"),
        new("Krautrock", "Progressive Rock"),
        new("Canterbury Scene", "Progressive Rock"),
        new("Zeuhl", "Progressive Rock"),
        new("Grunge", "Alternative Rock"),
        new("Britpop", "Alternative Rock"),
        new("Indie Rock", "Alternative Rock"),
        new("Hardcore Punk", "Punk Rock"),
        new("Post-Punk", "Punk Rock"),
        new("New Wave", "Punk Rock"),
    ];

    public static Genre Create(
        string canonicalName,
        Guid? parentGenreId,
        string? description,
        int displayOrder,
        DateTimeOffset now)
    {
        var name = NameNormalization.CollapseWhitespace(
            Guard.RequiredText(canonicalName, "Genre canonical name"));
        return new Genre(
            name,
            parentGenreId is null
                ? null
                : Guard.RequiredId(parentGenreId.Value, "Parent genre id"),
            DescriptiveText.OptionalLongText(description, "Genre description"),
            RequireDisplayOrder(displayOrder),
            now);
    }

    /// <summary>Derives the stable slug from the normalized canonical name.</summary>
    public static string Slugify(string canonicalName) =>
        NameNormalization.Normalize(canonicalName).Replace(' ', '-');

    public void Rename(string canonicalName, DateTimeOffset now)
    {
        CanonicalName = NameNormalization.CollapseWhitespace(
            Guard.RequiredText(canonicalName, "Genre canonical name"));
        NormalizedCanonicalName = NameNormalization.Normalize(CanonicalName);
        UpdatedAt = now;
    }

    public void UpdateDetails(string? description, int displayOrder, DateTimeOffset now)
    {
        Description = DescriptiveText.OptionalLongText(
            description, "Genre description");
        DisplayOrder = RequireDisplayOrder(displayOrder);
        UpdatedAt = now;
    }

    /// <summary>
    /// Reparents the genre. Depth and cycle validation needs the parent
    /// and children, so it lives in the use case; the domain only rejects
    /// self-parenting here.
    /// </summary>
    public void SetParent(Guid? parentGenreId, DateTimeOffset now)
    {
        if (parentGenreId == Id)
        {
            throw new DomainException("A genre cannot be its own parent.");
        }

        ParentGenreId = parentGenreId is null
            ? null
            : Guard.RequiredId(parentGenreId.Value, "Parent genre id");
        UpdatedAt = now;
    }

    public void Activate(DateTimeOffset now)
    {
        IsActive = true;
        UpdatedAt = now;
    }

    public void Deactivate(DateTimeOffset now)
    {
        IsActive = false;
        UpdatedAt = now;
    }

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The genre is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The genre is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }

    private static int RequireDisplayOrder(int displayOrder)
    {
        if (displayOrder < 0)
        {
            throw new DomainException("Genre display order must not be negative.");
        }

        return displayOrder;
    }
}

/// <summary>
/// Typed alias of a Genre (step 3.3, Q7-style rules): normalized form
/// unique per Genre; the same normalized alias may exist for different
/// Genres and is then ambiguous; an alias equal to another Genre's
/// canonical name is blocked without Admin override and note.
/// </summary>
public sealed class GenreAlias
{
    private GenreAlias()
    {
    }

    private GenreAlias(
        Guid genreId,
        string alias,
        GenreAliasType aliasType,
        string? note,
        DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        GenreId = genreId;
        Alias = alias;
        NormalizedAlias = NameNormalization.Normalize(alias);
        AliasType = aliasType.ToStorageValue();
        Note = note;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid GenreId { get; private set; }

    public string Alias { get; private set; } = string.Empty;

    public string NormalizedAlias { get; private set; } = string.Empty;

    /// <summary>Physical alias-type value (step 3.3).</summary>
    public string AliasType { get; private set; } = string.Empty;

    public string? Note { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static GenreAlias Create(
        Guid genreId,
        string alias,
        GenreAliasType aliasType,
        string? note,
        DateTimeOffset now) =>
        new(
            Guard.RequiredId(genreId, "Genre id"),
            NameNormalization.CollapseWhitespace(
                Guard.RequiredText(alias, "Genre alias")),
            aliasType,
            string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            now);

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The genre alias is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The genre alias is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }
}

/// <summary>
/// Shared shape of the Title/Song genre associations. The two
/// classifications are independent: Title genres are never copied to
/// Songs and Song genres never aggregate into Titles. Soft-deleted like
/// the other association rows in this catalog (TitleSong precedent).
/// </summary>
public abstract class GenreAssignmentBase
{
    protected GenreAssignmentBase()
    {
    }

    protected GenreAssignmentBase(Guid genreId, DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        GenreId = Guard.RequiredId(genreId, "Genre id");
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid GenreId { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    protected void Touch(DateTimeOffset now) => UpdatedAt = now;

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The genre assignment is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The genre assignment is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }
}

/// <summary>Genre tag on a canonical Title (step 3.3).</summary>
public sealed class TitleGenre : GenreAssignmentBase
{
    private TitleGenre()
    {
    }

    private TitleGenre(Guid titleId, Guid genreId, DateTimeOffset createdAt)
        : base(genreId, createdAt)
    {
        TitleId = titleId;
    }

    public Guid TitleId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointTitle(Guid titleId, DateTimeOffset now)
    {
        TitleId = Guard.RequiredId(titleId, "Title id");
        Touch(now);
    }

    public static TitleGenre Create(Guid titleId, Guid genreId, DateTimeOffset now) =>
        new(Guard.RequiredId(titleId, "Title id"), genreId, now);
}

/// <summary>Genre tag on a canonical Song (step 3.3).</summary>
public sealed class SongGenre : GenreAssignmentBase
{
    private SongGenre()
    {
    }

    private SongGenre(Guid songId, Guid genreId, DateTimeOffset createdAt)
        : base(genreId, createdAt)
    {
        SongId = songId;
    }

    public Guid SongId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointSong(Guid songId, DateTimeOffset now)
    {
        SongId = Guard.RequiredId(songId, "Song id");
        Touch(now);
    }

    public static SongGenre Create(Guid songId, Guid genreId, DateTimeOffset now) =>
        new(Guard.RequiredId(songId, "Song id"), genreId, now);
}
