using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>Descriptive grouping of a Role (step 3.1); never a substitute
/// for context applicability.</summary>
public enum RoleCategory
{
    Performance,
    Composition,
    Production,
    Technical,
    Other,
}

/// <summary>Contexts in which a Role may be used (step 3.1).</summary>
public enum RoleContextKind
{
    LineUpMember,
    TitleCredit,
    SongCredit,
    RecordingCredit,
}

public static class RoleCategoryExtensions
{
    public static string ToStorageValue(this RoleCategory category) => category switch
    {
        RoleCategory.Performance => "performance",
        RoleCategory.Composition => "composition",
        RoleCategory.Production => "production",
        RoleCategory.Technical => "technical",
        RoleCategory.Other => "other",
        _ => throw new DomainException($"Unknown role category '{category}'."),
    };

    public static RoleCategory ParseCategory(string value) =>
        value.Trim().ToLowerInvariant() switch
        {
            "performance" => RoleCategory.Performance,
            "composition" => RoleCategory.Composition,
            "production" => RoleCategory.Production,
            "technical" => RoleCategory.Technical,
            "other" => RoleCategory.Other,
            _ => throw new DomainException($"Unknown role category '{value}'."),
        };
}

public static class RoleContextKindExtensions
{
    public static string ToStorageValue(this RoleContextKind context) => context switch
    {
        RoleContextKind.LineUpMember => "line_up_member",
        RoleContextKind.TitleCredit => "title_credit",
        RoleContextKind.SongCredit => "song_credit",
        RoleContextKind.RecordingCredit => "recording_credit",
        _ => throw new DomainException($"Unknown role context '{context}'."),
    };

    public static RoleContextKind ParseContext(string value) =>
        value.Trim().ToLowerInvariant() switch
        {
            "line_up_member" => RoleContextKind.LineUpMember,
            "title_credit" => RoleContextKind.TitleCredit,
            "song_credit" => RoleContextKind.SongCredit,
            "recording_credit" => RoleContextKind.RecordingCredit,
            _ => throw new DomainException($"Unknown role context '{value}'."),
        };
}

/// <summary>One seed entry for the administered Role catalog (step 3.1).</summary>
public sealed record RoleSeed(
    string CanonicalName,
    RoleCategory Category,
    IReadOnlyList<RoleContextKind> Contexts);

/// <summary>
/// Administered catalog of contextual roles. A Role is never a permanent
/// Person attribute; applicability is explicit per context through
/// <see cref="RoleContext"/> rows. Translations of a Role name are
/// localization, not aliases or distinct Roles (Q7); "lead vocals" and
/// "vocals" are distinct Roles.
/// </summary>
public sealed class Role
{
    private Role()
    {
    }

    private Role(
        string canonicalName,
        string slug,
        RoleCategory category,
        string? description,
        int displayOrder,
        DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        CanonicalName = canonicalName;
        NormalizedCanonicalName = NameNormalization.Normalize(canonicalName);
        Slug = slug;
        Category = category.ToStorageValue();
        Description = description;
        DisplayOrder = displayOrder;
        IsActive = true;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public string CanonicalName { get; private set; } = string.Empty;

    /// <summary>Q7-normalized canonical name; unique among live Roles.</summary>
    public string NormalizedCanonicalName { get; private set; } = string.Empty;

    /// <summary>Stable slug; a rename never changes it (step 3.1).</summary>
    public string Slug { get; private set; } = string.Empty;

    /// <summary>Physical category value (step 3.1); see <see cref="RoleCategory"/>.</summary>
    public string Category { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public int DisplayOrder { get; private set; }

    public bool IsActive { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>
    /// Extended seed vocabulary (step 3.1), not exhaustive. Context
    /// applicability follows the approved starter vocabulary, extended to
    /// the new names by the same pattern; RecordingCredit contexts are
    /// seeded now so the future Recording slice needs no re-seed.
    /// </summary>
    public static IReadOnlyList<RoleSeed> Seeds { get; } =
    [
        Performance("lead vocals", lineUp: true),
        Performance("vocals", lineUp: true),
        Performance("backing vocals", lineUp: false),
        Performance("lead guitar", lineUp: true),
        Performance("rhythm guitar", lineUp: true),
        Performance("acoustic guitar", lineUp: true),
        Performance("bass guitar", lineUp: true),
        Performance("drums", lineUp: true),
        Performance("percussion", lineUp: true),
        Performance("keyboards", lineUp: true),
        Performance("piano", lineUp: true),
        Performance("organ", lineUp: true),
        Performance("synthesizer", lineUp: true),
        Performance("harmonica", lineUp: true),
        Performance("violin", lineUp: true),
        Performance("cello", lineUp: true),
        Performance("flute", lineUp: true),
        Performance("saxophone", lineUp: true),
        Performance("trumpet", lineUp: true),
        new("composer", RoleCategory.Composition, [RoleContextKind.SongCredit]),
        new("lyricist", RoleCategory.Composition, [RoleContextKind.SongCredit]),
        new("arranger", RoleCategory.Composition,
            [RoleContextKind.TitleCredit, RoleContextKind.SongCredit]),
        new("orchestrator", RoleCategory.Composition,
            [RoleContextKind.TitleCredit, RoleContextKind.SongCredit]),
        new("producer", RoleCategory.Production,
            [RoleContextKind.TitleCredit, RoleContextKind.RecordingCredit]),
        new("co-producer", RoleCategory.Production,
            [RoleContextKind.TitleCredit, RoleContextKind.RecordingCredit]),
        new("executive producer", RoleCategory.Production,
            [RoleContextKind.TitleCredit, RoleContextKind.RecordingCredit]),
        new("recording engineer", RoleCategory.Technical,
            [RoleContextKind.TitleCredit, RoleContextKind.RecordingCredit]),
        new("mixing engineer", RoleCategory.Technical,
            [RoleContextKind.TitleCredit, RoleContextKind.RecordingCredit]),
        new("mastering engineer", RoleCategory.Technical,
            [RoleContextKind.TitleCredit, RoleContextKind.RecordingCredit]),
        new("editor", RoleCategory.Technical,
            [RoleContextKind.TitleCredit, RoleContextKind.RecordingCredit]),
    ];

    private static RoleSeed Performance(string name, bool lineUp) => new(
        name,
        RoleCategory.Performance,
        lineUp
            ?
            [
                RoleContextKind.LineUpMember, RoleContextKind.TitleCredit,
                RoleContextKind.SongCredit, RoleContextKind.RecordingCredit,
            ]
            :
            [
                RoleContextKind.TitleCredit, RoleContextKind.SongCredit,
                RoleContextKind.RecordingCredit,
            ]);

    public static Role Create(
        string canonicalName,
        RoleCategory category,
        string? description,
        int displayOrder,
        DateTimeOffset now)
    {
        var name = NameNormalization.CollapseWhitespace(
            Guard.RequiredText(canonicalName, "Role canonical name"));
        return new Role(
            name,
            Slugify(name),
            category,
            string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            RequireDisplayOrder(displayOrder),
            now);
    }

    /// <summary>Derives the stable slug from the normalized canonical name.</summary>
    public static string Slugify(string canonicalName) =>
        NameNormalization.Normalize(canonicalName).Replace(' ', '-');

    public void Rename(string canonicalName, DateTimeOffset now)
    {
        CanonicalName = NameNormalization.CollapseWhitespace(
            Guard.RequiredText(canonicalName, "Role canonical name"));
        NormalizedCanonicalName = NameNormalization.Normalize(CanonicalName);
        UpdatedAt = now;
    }

    public void UpdateDetails(
        RoleCategory category, string? description, int displayOrder, DateTimeOffset now)
    {
        Category = category.ToStorageValue();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        DisplayOrder = RequireDisplayOrder(displayOrder);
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
            throw new DomainException("The role is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The role is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }

    private static int RequireDisplayOrder(int displayOrder)
    {
        if (displayOrder < 0)
        {
            throw new DomainException("Role display order must not be negative.");
        }

        return displayOrder;
    }
}

/// <summary>
/// Explicit applicability of a Role in one context (step 3.1). Soft-deleted
/// like the other association rows in this catalog (TitleSong precedent),
/// so history stays auditable; uniqueness holds among live rows.
/// </summary>
public sealed class RoleContext
{
    private RoleContext()
    {
    }

    private RoleContext(Guid roleId, RoleContextKind context, DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        RoleId = roleId;
        Context = context.ToStorageValue();
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid RoleId { get; private set; }

    /// <summary>Physical context value (step 3.1); see <see cref="RoleContextKind"/>.</summary>
    public string Context { get; private set; } = string.Empty;

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static RoleContext Create(Guid roleId, RoleContextKind context, DateTimeOffset now) =>
        new(Guard.RequiredId(roleId, "Role id"), context, now);

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The role context is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The role context is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }
}

/// <summary>
/// A genuine alias of a Role (Q7): alternate or historical nomenclature,
/// never a translation. Normalized form is unique per Role; the same
/// normalized alias may exist for different Roles and is then ambiguous.
/// Aliases are catalog-wide and inherit the Role's contexts.
/// </summary>
public sealed class RoleAlias
{
    private RoleAlias()
    {
    }

    private RoleAlias(Guid roleId, string alias, string? note, DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        RoleId = roleId;
        Alias = alias;
        NormalizedAlias = NameNormalization.Normalize(alias);
        Note = note;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid RoleId { get; private set; }

    public string Alias { get; private set; } = string.Empty;

    public string NormalizedAlias { get; private set; } = string.Empty;

    public string? Note { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static RoleAlias Create(
        Guid roleId, string alias, string? note, DateTimeOffset now) =>
        new(
            Guard.RequiredId(roleId, "Role id"),
            NameNormalization.CollapseWhitespace(
                Guard.RequiredText(alias, "Role alias")),
            string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            now);

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The role alias is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The role alias is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }
}
