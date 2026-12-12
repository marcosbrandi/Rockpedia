using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>One seed entry for the administered TitleType catalog (step 3.2).</summary>
public sealed record TitleTypeSeed(
    string Code,
    string Name,
    bool IsCollectionEligible,
    bool IsRatingEligible);

/// <summary>
/// Administered catalog describing the nature of a Title (album, EP, ...).
/// It has no Draft/Published/Archived lifecycle of its own (slice-2 owner
/// answer 5); it is deactivated with <see cref="IsActive"/> instead.
/// Eligibility is a property of the type, not of individual Titles, and a
/// newly created type defaults to not eligible for either collection or
/// rating until an Admin enables it (step 3.2).
/// </summary>
public sealed class TitleType
{
    private TitleType()
    {
    }

    private TitleType(string code, string name, DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        Code = code;
        Name = name;
        IsActive = true;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    /// <summary>Stable catalog key, lowercase snake_case (for example <c>live_album</c>).</summary>
    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    public bool IsCollectionEligible { get; private set; }

    public bool IsRatingEligible { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>
    /// Seed types (step 3.2). Rating eligibility follows the same list as
    /// collection eligibility (slice-2 owner answer 6); <c>other</c> is
    /// eligible for neither. The persistence slice seeds these rows.
    /// </summary>
    public static IReadOnlyList<TitleTypeSeed> Seeds { get; } =
    [
        new("album", "Album", true, true),
        new("ep", "EP", true, true),
        new("single", "Single", true, true),
        new("compilation", "Compilation", true, true),
        new("live_album", "Live album", true, true),
        new("soundtrack", "Soundtrack", true, true),
        new("demo", "Demo", true, true),
        new("box_set", "Box set", true, true),
        new("other", "Other", false, false),
    ];

    public static TitleType Create(string code, string name, DateTimeOffset now) =>
        new(NormalizeCode(code), Guard.RequiredText(name, "Title type name"), now);

    public static TitleType CreateFromSeed(TitleTypeSeed seed, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(seed);
        var titleType = Create(seed.Code, seed.Name, now);
        titleType.IsCollectionEligible = seed.IsCollectionEligible;
        titleType.IsRatingEligible = seed.IsRatingEligible;
        return titleType;
    }

    public void Rename(string name, DateTimeOffset now)
    {
        Name = Guard.RequiredText(name, "Title type name");
        UpdatedAt = now;
    }

    public void SetEligibility(bool isCollectionEligible, bool isRatingEligible, DateTimeOffset now)
    {
        IsCollectionEligible = isCollectionEligible;
        IsRatingEligible = isRatingEligible;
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
            throw new DomainException("The title type is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The title type is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }

    private static string NormalizeCode(string code)
    {
        var value = Guard.RequiredText(code, "Title type code").ToLowerInvariant();
        if (value.Any(c => !(char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '_'))
            || value.StartsWith('_')
            || value.EndsWith('_')
            || value.Contains("__", StringComparison.Ordinal))
        {
            throw new DomainException(
                "Title type code must be lowercase snake_case (letters, digits and single underscores).");
        }

        return value;
    }
}
