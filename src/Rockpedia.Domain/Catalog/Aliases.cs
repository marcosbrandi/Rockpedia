using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>Person alias kinds (step 3.1).</summary>
public enum PersonAliasType
{
    StageName,
    Pseudonym,
    FormerName,
    SpellingVariant,
    Other,
}

/// <summary>Artist alias kinds (step 3.1).</summary>
public enum ArtistAliasType
{
    FormerName,
    Abbreviation,
    SpellingVariant,
    AlternateBilling,
    Other,
}

public static class AliasTypeExtensions
{
    public static string ToStorageValue(this PersonAliasType aliasType) => aliasType switch
    {
        PersonAliasType.StageName => "stage_name",
        PersonAliasType.Pseudonym => "pseudonym",
        PersonAliasType.FormerName => "former_name",
        PersonAliasType.SpellingVariant => "spelling_variant",
        PersonAliasType.Other => "other",
        _ => throw new DomainException($"Unknown person alias type '{aliasType}'."),
    };

    public static PersonAliasType ParsePersonAliasType(string value) =>
        value.Trim().ToLowerInvariant() switch
        {
            "stage_name" => PersonAliasType.StageName,
            "pseudonym" => PersonAliasType.Pseudonym,
            "former_name" => PersonAliasType.FormerName,
            "spelling_variant" => PersonAliasType.SpellingVariant,
            "other" => PersonAliasType.Other,
            _ => throw new DomainException($"Unknown person alias type '{value}'."),
        };

    public static string ToStorageValue(this ArtistAliasType aliasType) => aliasType switch
    {
        ArtistAliasType.FormerName => "former_name",
        ArtistAliasType.Abbreviation => "abbreviation",
        ArtistAliasType.SpellingVariant => "spelling_variant",
        ArtistAliasType.AlternateBilling => "alternate_billing",
        ArtistAliasType.Other => "other",
        _ => throw new DomainException($"Unknown artist alias type '{aliasType}'."),
    };

    public static ArtistAliasType ParseArtistAliasType(string value) =>
        value.Trim().ToLowerInvariant() switch
        {
            "former_name" => ArtistAliasType.FormerName,
            "abbreviation" => ArtistAliasType.Abbreviation,
            "spelling_variant" => ArtistAliasType.SpellingVariant,
            "alternate_billing" => ArtistAliasType.AlternateBilling,
            "other" => ArtistAliasType.Other,
            _ => throw new DomainException($"Unknown artist alias type '{value}'."),
        };
}

/// <summary>
/// Shared shape of the typed Person/Artist alias tables (step 3.1): alias
/// text with Q7 normalized form, optional Q6 validity dates, optional note
/// and display order. The normalized alias is unique per owner among live
/// rows; the same alias may belong to different owners and is then
/// ambiguous. An alias match never authorizes an automatic merge.
/// </summary>
public abstract class AliasBase
{
    public const int AliasMaxLength = 200;

    protected AliasBase()
    {
    }

    protected AliasBase(
        string alias,
        PartialDate? validFrom,
        PartialDate? validTo,
        string? note,
        int? displayOrder,
        DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        Alias = RequireAlias(alias);
        NormalizedAlias = NameNormalization.Normalize(Alias);
        ValidFrom = validFrom;
        ValidTo = validTo;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        DisplayOrder = RequireDisplayOrder(displayOrder);
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public string Alias { get; private set; } = string.Empty;

    public string NormalizedAlias { get; private set; } = string.Empty;

    public PartialDate? ValidFrom { get; private set; }

    public PartialDate? ValidTo { get; private set; }

    public string? Note { get; private set; }

    public int? DisplayOrder { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Q6 definite validity inconsistency; a warning, never a blocker.</summary>
    public bool HasDefiniteChronologyWarning =>
        ValidFrom is not null && ValidTo is not null && ValidTo.IsDefinitelyBefore(ValidFrom);

    protected void Touch(DateTimeOffset now) => UpdatedAt = now;

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The alias is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The alias is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }

    private static string RequireAlias(string alias)
    {
        var value = NameNormalization.CollapseWhitespace(
            Guard.RequiredText(alias, "Alias"));
        if (value.Length > AliasMaxLength)
        {
            throw new DomainException(
                $"Alias must be at most {AliasMaxLength} characters.");
        }

        return value;
    }

    private static int? RequireDisplayOrder(int? displayOrder)
    {
        if (displayOrder is <= 0)
        {
            throw new DomainException("Alias display order must be greater than zero.");
        }

        return displayOrder;
    }
}

/// <summary>Stage names, pseudonyms and name variants of a Person (step 3.1).</summary>
public sealed class PersonAlias : AliasBase
{
    private PersonAlias()
    {
    }

    private PersonAlias(
        Guid personId,
        string alias,
        PersonAliasType aliasType,
        PartialDate? validFrom,
        PartialDate? validTo,
        string? note,
        int? displayOrder,
        DateTimeOffset createdAt)
        : base(alias, validFrom, validTo, note, displayOrder, createdAt)
    {
        PersonId = personId;
        AliasType = aliasType.ToStorageValue();
    }

    public Guid PersonId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointPerson(Guid personId, DateTimeOffset now)
    {
        PersonId = Guard.RequiredId(personId, "Person id");
        Touch(now);
    }

    /// <summary>Physical alias-type value (step 3.1).</summary>
    public string AliasType { get; private set; } = string.Empty;

    public static PersonAlias Create(
        Guid personId,
        string alias,
        PersonAliasType aliasType,
        PartialDate? validFrom,
        PartialDate? validTo,
        string? note,
        int? displayOrder,
        DateTimeOffset now) =>
        new(
            Guard.RequiredId(personId, "Person id"),
            alias,
            aliasType,
            validFrom,
            validTo,
            note,
            displayOrder,
            now);
}

/// <summary>Former names, abbreviations and billing variants of an Artist.</summary>
public sealed class ArtistAlias : AliasBase
{
    private ArtistAlias()
    {
    }

    private ArtistAlias(
        Guid artistId,
        string alias,
        ArtistAliasType aliasType,
        PartialDate? validFrom,
        PartialDate? validTo,
        string? note,
        int? displayOrder,
        DateTimeOffset createdAt)
        : base(alias, validFrom, validTo, note, displayOrder, createdAt)
    {
        ArtistId = artistId;
        AliasType = aliasType.ToStorageValue();
    }

    public Guid ArtistId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointArtist(Guid artistId, DateTimeOffset now)
    {
        ArtistId = Guard.RequiredId(artistId, "Artist id");
        Touch(now);
    }

    /// <summary>Physical alias-type value (step 3.1).</summary>
    public string AliasType { get; private set; } = string.Empty;

    public static ArtistAlias Create(
        Guid artistId,
        string alias,
        ArtistAliasType aliasType,
        PartialDate? validFrom,
        PartialDate? validTo,
        string? note,
        int? displayOrder,
        DateTimeOffset now) =>
        new(
            Guard.RequiredId(artistId, "Artist id"),
            alias,
            aliasType,
            validFrom,
            validTo,
            note,
            displayOrder,
            now);
}
