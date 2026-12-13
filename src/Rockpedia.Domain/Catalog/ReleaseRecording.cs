using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>
/// One specific captured performance of a Song (owner-approved
/// recording-aware model, 2026-12-08). A materially different performance
/// is a distinct Recording; variants of the same performance are
/// <see cref="RecordingVersion"/> rows. Structural fields only in this
/// slice: an optional display name distinguishes performances of the same
/// Song. Q11: at least one <see cref="RecordingArtist"/> is required
/// before publication; a Draft may have none. Optional recording date
/// (Q6 partial date) and recording location entered in the
/// descriptive-fields step (2026-12-12).
/// </summary>
public sealed class Recording : CatalogEntity
{
    public const int DisplayNameMaxLength = 200;

    private Recording()
    {
    }

    private Recording(Guid songId, string? displayName, DateTimeOffset createdAt)
        : base(createdAt)
    {
        SongId = songId;
        DisplayName = NormalizeOptional(displayName);
    }

    public Guid SongId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointSong(Guid songId, DateTimeOffset now)
    {
        SongId = Guard.RequiredId(songId, "Song id");
        Touch(now);
    }

    public string? DisplayName { get; private set; }

    public PartialDate? RecordingDate { get; private set; }

    public string? RecordingLocation { get; private set; }

    public static Recording Create(
        Guid songId,
        string? displayName,
        DateTimeOffset now,
        PartialDate? recordingDate = null,
        string? recordingLocation = null)
    {
        var recording = new Recording(
            Guard.RequiredId(songId, "Song id"), displayName, now);
        recording.SetDescriptiveFields(recordingDate, recordingLocation);
        return recording;
    }

    public void Rename(string? displayName, DateTimeOffset now)
    {
        DisplayName = NormalizeOptional(displayName);
        Touch(now);
    }

    public void UpdateDescriptiveFields(
        PartialDate? recordingDate, string? recordingLocation, DateTimeOffset now)
    {
        SetDescriptiveFields(recordingDate, recordingLocation);
        Touch(now);
    }

    private void SetDescriptiveFields(
        PartialDate? recordingDate, string? recordingLocation)
    {
        RecordingDate = recordingDate;
        RecordingLocation = DescriptiveText.OptionalShortText(
            recordingLocation, "Recording location");
    }

    internal static string? NormalizeOptional(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var collapsed = NameNormalization.CollapseWhitespace(value);
        if (collapsed.Length > DisplayNameMaxLength)
        {
            throw new DomainException(
                $"Recording display name must be at most {DisplayNameMaxLength} characters.");
        }

        return collapsed;
    }
}

/// <summary>
/// Pure association between a Recording and one of its Artists (Q11).
/// Recording and Track artists are independent and are never inferred
/// from each other. Pure association rows are hard-deleted when removed
/// (P1-A), with history preserved by the audit log.
/// </summary>
public sealed class RecordingArtist
{
    private RecordingArtist()
    {
    }

    private RecordingArtist(
        Guid recordingId, Guid artistId, int? displayPosition, DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        RecordingId = recordingId;
        ArtistId = artistId;
        DisplayPosition = RequireDisplayPosition(displayPosition);
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid RecordingId { get; private set; }

    public Guid ArtistId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointArtist(Guid artistId, DateTimeOffset now)
    {
        ArtistId = Guard.RequiredId(artistId, "Artist id");
        UpdatedAt = now;
    }

    public int? DisplayPosition { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static RecordingArtist Create(
        Guid recordingId, Guid artistId, int? displayPosition, DateTimeOffset now) =>
        new(
            Guard.RequiredId(recordingId, "Recording id"),
            Guard.RequiredId(artistId, "Artist id"),
            displayPosition,
            now);

    public void SetDisplayPosition(int? displayPosition, DateTimeOffset now)
    {
        DisplayPosition = RequireDisplayPosition(displayPosition);
        UpdatedAt = now;
    }

    internal static int? RequireDisplayPosition(int? displayPosition)
    {
        if (displayPosition is <= 0)
        {
            throw new DomainException("Display position must be greater than zero.");
        }

        return displayPosition;
    }
}

/// <summary>RecordingVersion kinds: variants of one performance, never a
/// separate performance (2026-12-08).</summary>
public enum RecordingVersionKind
{
    Original,
    Mix,
    Edit,
    Remaster,
    Other,
}

public static class RecordingVersionKindExtensions
{
    public static string ToStorageValue(this RecordingVersionKind kind) => kind switch
    {
        RecordingVersionKind.Original => "original",
        RecordingVersionKind.Mix => "mix",
        RecordingVersionKind.Edit => "edit",
        RecordingVersionKind.Remaster => "remaster",
        RecordingVersionKind.Other => "other",
        _ => throw new DomainException($"Unknown recording version kind '{kind}'."),
    };

    public static RecordingVersionKind ParseKind(string value) =>
        value.Trim().ToLowerInvariant() switch
        {
            "original" => RecordingVersionKind.Original,
            "mix" => RecordingVersionKind.Mix,
            "edit" => RecordingVersionKind.Edit,
            "remaster" => RecordingVersionKind.Remaster,
            "other" => RecordingVersionKind.Other,
            _ => throw new DomainException(
                $"Unknown recording version kind '{value}'."),
        };
}

/// <summary>
/// A variant of one Recording (mix, edit, remaster). Every Recording has
/// exactly one default version (P1-B): the partial unique index enforces
/// at most one live default and use cases guarantee at least one
/// transactionally — creating a Recording creates its default version,
/// setting a new default swaps atomically, and the default cannot be
/// soft-deleted without a replacement in the same operation.
/// </summary>
public sealed class RecordingVersion
{
    public const int NameMaxLength = 200;

    private RecordingVersion()
    {
    }

    private RecordingVersion(
        Guid recordingId,
        string name,
        RecordingVersionKind kind,
        bool isDefault,
        DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        RecordingId = recordingId;
        Name = NormalizeName(name);
        Kind = kind.ToStorageValue();
        IsDefault = isDefault;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid RecordingId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Physical kind value.</summary>
    public string Kind { get; private set; } = string.Empty;

    public bool IsDefault { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static RecordingVersion Create(
        Guid recordingId,
        string name,
        RecordingVersionKind kind,
        bool isDefault,
        DateTimeOffset now) =>
        new(Guard.RequiredId(recordingId, "Recording id"), name, kind, isDefault, now);

    /// <summary>The default version created together with a new Recording.</summary>
    public static RecordingVersion CreateDefault(Guid recordingId, DateTimeOffset now) =>
        Create(recordingId, "Original", RecordingVersionKind.Original, true, now);

    public void Rename(string name, RecordingVersionKind kind, DateTimeOffset now)
    {
        Name = NormalizeName(name);
        Kind = kind.ToStorageValue();
        UpdatedAt = now;
    }

    public void MarkDefault(DateTimeOffset now)
    {
        IsDefault = true;
        UpdatedAt = now;
    }

    public void ClearDefault(DateTimeOffset now)
    {
        IsDefault = false;
        UpdatedAt = now;
    }

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The recording version is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The recording version is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }

    private static string NormalizeName(string name)
    {
        var collapsed = NameNormalization.CollapseWhitespace(
            Guard.RequiredText(name, "Recording version name"));
        if (collapsed.Length > NameMaxLength)
        {
            throw new DomainException(
                $"Recording version name must be at most {NameMaxLength} characters.");
        }

        return collapsed;
    }
}

/// <summary>
/// Performance-specific Person/Role credit on one Recording (step 3.1,
/// included in this slice by owner answer 2026-12-12). It is
/// authoritative for that Recording when present and is never auto-copied
/// to or from SongCredit; composition credits stay on Song.
/// </summary>
public sealed class RecordingCredit : CreditBase
{
    private RecordingCredit()
    {
    }

    private RecordingCredit(
        Guid recordingId,
        Guid personId,
        Guid roleId,
        string? creditedAs,
        string? creditDetail,
        int? displayOrder,
        DateTimeOffset createdAt)
        : base(personId, roleId, creditedAs, creditDetail, displayOrder, createdAt)
    {
        RecordingId = recordingId;
    }

    public Guid RecordingId { get; private set; }

    public static RecordingCredit Create(
        Guid recordingId,
        Guid personId,
        Guid roleId,
        string? creditedAs,
        string? creditDetail,
        int? displayOrder,
        DateTimeOffset now) =>
        new(
            Guard.RequiredId(recordingId, "Recording id"),
            Guard.RequiredId(personId, "Person id"),
            Guard.RequiredId(roleId, "Role id"),
            creditedAs,
            creditDetail,
            displayOrder,
            now);
}

/// <summary>One seed entry for the administered ReleaseFormat catalog.</summary>
public sealed record ReleaseFormatSeed(string Code, string Name);

/// <summary>
/// Reusable administered format catalog (LP, CD, cassette, digital...),
/// referenced by every ReleaseMedium; it is never replaced by per-medium
/// free text (2026-12-08). Deactivated instead of physically deleted
/// while referenced (P1-A/P1-C).
/// </summary>
public sealed class ReleaseFormat
{
    private ReleaseFormat()
    {
    }

    private ReleaseFormat(string code, string name, int displayOrder, DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        Code = code;
        Name = name;
        DisplayOrder = displayOrder;
        IsActive = true;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    /// <summary>Stable catalog key, lowercase snake_case.</summary>
    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public int DisplayOrder { get; private set; }

    public bool IsActive { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>
    /// Seed formats: the formats named in the architecture documents
    /// (LP, CD, K7/cassette, SP) plus digital and other.
    /// </summary>
    public static IReadOnlyList<ReleaseFormatSeed> Seeds { get; } =
    [
        new("lp", "LP"),
        new("cd", "CD"),
        new("cassette", "Cassette"),
        new("sp", "SP"),
        new("digital", "Digital"),
        new("other", "Other"),
    ];

    public static ReleaseFormat Create(
        string code, string name, int displayOrder, DateTimeOffset now) =>
        new(
            NormalizeCode(code),
            Guard.RequiredText(name, "Release format name"),
            RequireDisplayOrder(displayOrder),
            now);

    public void Rename(string name, DateTimeOffset now)
    {
        Name = Guard.RequiredText(name, "Release format name");
        UpdatedAt = now;
    }

    public void SetDisplayOrder(int displayOrder, DateTimeOffset now)
    {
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
            throw new DomainException("The release format is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The release format is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }

    private static int RequireDisplayOrder(int displayOrder)
    {
        if (displayOrder < 0)
        {
            throw new DomainException(
                "Release format display order must not be negative.");
        }

        return displayOrder;
    }

    private static string NormalizeCode(string code)
    {
        var value = Guard.RequiredText(code, "Release format code").ToLowerInvariant();
        if (value.Any(c => !(char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '_'))
            || value.StartsWith('_')
            || value.EndsWith('_')
            || value.Contains("__", StringComparison.Ordinal))
        {
            throw new DomainException(
                "Release format code must be lowercase snake_case " +
                "(letters, digits and single underscores).");
        }

        return value;
    }
}

/// <summary>
/// A concrete publication/edition. A Release may contain multiple
/// Titles, including Titles by different Artists, and has no required
/// direct Artist (2026-12-08). Optional edition name, Q6 partial
/// release date and ISO country code, plus record label, catalog number
/// and barcode from the descriptive-fields step (2026-12-12). There is
/// no universal
/// natural key for duplicate detection (P1-A).
/// </summary>
public sealed class Release : CatalogEntity
{
    public const int EditionNameMaxLength = 200;
    public const int RecordLabelMaxLength = 200;
    public const int CatalogNumberMaxLength = 100;
    public const int BarcodeMaxLength = 50;

    private Release()
    {
    }

    private Release(
        string? editionName,
        PartialDate? releaseDate,
        string? countryCode,
        DateTimeOffset createdAt)
        : base(createdAt)
    {
        EditionName = NormalizeEditionName(editionName);
        ReleaseDate = releaseDate;
        CountryCode = NormalizeCountryCode(countryCode);
    }

    public string? EditionName { get; private set; }

    public PartialDate? ReleaseDate { get; private set; }

    /// <summary>Optional ISO 3166-1 alpha-2 country code, uppercase.</summary>
    public string? CountryCode { get; private set; }

    public string? RecordLabel { get; private set; }

    public string? CatalogNumber { get; private set; }

    public string? Barcode { get; private set; }

    public static Release Create(
        string? editionName,
        PartialDate? releaseDate,
        string? countryCode,
        DateTimeOffset now,
        string? recordLabel = null,
        string? catalogNumber = null,
        string? barcode = null)
    {
        var release = new Release(editionName, releaseDate, countryCode, now);
        release.SetDescriptiveFields(recordLabel, catalogNumber, barcode);
        return release;
    }

    public void UpdateDetails(
        string? editionName,
        PartialDate? releaseDate,
        string? countryCode,
        string? recordLabel,
        string? catalogNumber,
        string? barcode,
        DateTimeOffset now)
    {
        EditionName = NormalizeEditionName(editionName);
        ReleaseDate = releaseDate;
        CountryCode = NormalizeCountryCode(countryCode);
        SetDescriptiveFields(recordLabel, catalogNumber, barcode);
        Touch(now);
    }

    private void SetDescriptiveFields(
        string? recordLabel, string? catalogNumber, string? barcode)
    {
        RecordLabel = DescriptiveText.OptionalShortText(
            recordLabel, "Release record label", RecordLabelMaxLength);
        CatalogNumber = DescriptiveText.OptionalShortText(
            catalogNumber, "Release catalog number", CatalogNumberMaxLength);
        Barcode = NormalizeBarcode(barcode);
    }

    private static string? NormalizeBarcode(string? value)
    {
        var barcode = DescriptiveText.OptionalShortText(
            value, "Release barcode", BarcodeMaxLength);
        if (barcode is not null
            && barcode.Any(c => !(char.IsAsciiLetterOrDigit(c) || c == '-')))
        {
            throw new DomainException(
                "Release barcode may contain only letters, digits and hyphens.");
        }

        return barcode;
    }

    private static string? NormalizeEditionName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var collapsed = NameNormalization.CollapseWhitespace(value);
        if (collapsed.Length > EditionNameMaxLength)
        {
            throw new DomainException(
                $"Release edition name must be at most {EditionNameMaxLength} characters.");
        }

        return collapsed;
    }

    private static string? NormalizeCountryCode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var code = value.Trim().ToUpperInvariant();
        if (code.Length != 2 || code.Any(c => !char.IsAsciiLetterUpper(c)))
        {
            throw new DomainException(
                "Release country code must be an ISO 3166-1 alpha-2 code " +
                "(two letters).");
        }

        return code;
    }
}

/// <summary>
/// Pure association between a Release and one Title it contains. Zero
/// Titles are allowed while identification is pending (Draft); hard-deleted
/// when removed (P1-A). The (Release, Title) pair is the composite-FK
/// target that guarantees a Track's Title belongs to its Release.
/// </summary>
public sealed class ReleaseTitle
{
    private ReleaseTitle()
    {
    }

    private ReleaseTitle(
        Guid releaseId, Guid titleId, int? displayPosition, DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        ReleaseId = releaseId;
        TitleId = titleId;
        DisplayPosition = RecordingArtist.RequireDisplayPosition(displayPosition);
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid ReleaseId { get; private set; }

    public Guid TitleId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointTitle(Guid titleId, DateTimeOffset now)
    {
        TitleId = Guard.RequiredId(titleId, "Title id");
        UpdatedAt = now;
    }

    public int? DisplayPosition { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static ReleaseTitle Create(
        Guid releaseId, Guid titleId, int? displayPosition, DateTimeOffset now) =>
        new(
            Guard.RequiredId(releaseId, "Release id"),
            Guard.RequiredId(titleId, "Title id"),
            displayPosition,
            now);

    public void SetDisplayPosition(int? displayPosition, DateTimeOffset now)
    {
        DisplayPosition = RecordingArtist.RequireDisplayPosition(displayPosition);
        UpdatedAt = now;
    }
}

/// <summary>
/// One concrete ordered medium within a Release, with exactly one
/// required ReleaseFormat and an optional identifier (2026-12-08).
/// Position is unique within the Release among live media; gaps are
/// permitted (Q3). A Release may mix formats across its media.
/// </summary>
public sealed class ReleaseMedium
{
    public const int IdentifierMaxLength = 100;

    private ReleaseMedium()
    {
    }

    private ReleaseMedium(
        Guid releaseId,
        Guid releaseFormatId,
        int position,
        string? identifier,
        DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        ReleaseId = releaseId;
        ReleaseFormatId = releaseFormatId;
        Position = RequirePosition(position);
        Identifier = NormalizeIdentifier(identifier);
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid ReleaseId { get; private set; }

    public Guid ReleaseFormatId { get; private set; }

    public int Position { get; private set; }

    public string? Identifier { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static ReleaseMedium Create(
        Guid releaseId,
        Guid releaseFormatId,
        int position,
        string? identifier,
        DateTimeOffset now) =>
        new(
            Guard.RequiredId(releaseId, "Release id"),
            Guard.RequiredId(releaseFormatId, "Release format id"),
            position,
            identifier,
            now);

    public void Update(
        Guid releaseFormatId, int position, string? identifier, DateTimeOffset now)
    {
        ReleaseFormatId = Guard.RequiredId(releaseFormatId, "Release format id");
        Position = RequirePosition(position);
        Identifier = NormalizeIdentifier(identifier);
        UpdatedAt = now;
    }

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The release medium is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The release medium is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }

    internal static int RequirePosition(int position)
    {
        if (position <= 0)
        {
            throw new DomainException("Position must be greater than zero.");
        }

        return position;
    }

    private static string? NormalizeIdentifier(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var collapsed = NameNormalization.CollapseWhitespace(value);
        if (collapsed.Length > IdentifierMaxLength)
        {
            throw new DomainException(
                $"Release medium identifier must be at most {IdentifierMaxLength} characters.");
        }

        return collapsed;
    }
}

/// <summary>
/// One entry of the only Release tracklist, ReleaseMedium to Track
/// (2026-12-08). A Track references its medium, its source Title and one
/// specific RecordingVersion; the Title must also be associated with the
/// Release owning the medium, enforced by composite foreign keys (P1-A)
/// using the redundant <see cref="ReleaseId"/>. Position is unique within
/// the medium among live tracks; separate media may each have a Track at
/// position 1 (Q3). Bonus tracks are Track-only rows: no TitleSong
/// membership is required (Q5). Q11: at least one TrackArtist is required
/// before the owning Release is published.
/// </summary>
public sealed class Track
{
    private Track()
    {
    }

    private Track(
        Guid releaseMediumId,
        Guid releaseId,
        Guid titleId,
        Guid recordingVersionId,
        int position,
        DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        ReleaseMediumId = releaseMediumId;
        ReleaseId = releaseId;
        TitleId = titleId;
        RecordingVersionId = recordingVersionId;
        Position = ReleaseMedium.RequirePosition(position);
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid ReleaseMediumId { get; private set; }

    /// <summary>Redundant Release id for composite-FK enforcement (P1-A).</summary>
    public Guid ReleaseId { get; private set; }

    public Guid TitleId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointTitle(Guid titleId, DateTimeOffset now)
    {
        TitleId = Guard.RequiredId(titleId, "Title id");
        UpdatedAt = now;
    }

    public Guid RecordingVersionId { get; private set; }

    public int Position { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Track Create(
        Guid releaseMediumId,
        Guid releaseId,
        Guid titleId,
        Guid recordingVersionId,
        int position,
        DateTimeOffset now) =>
        new(
            Guard.RequiredId(releaseMediumId, "Release medium id"),
            Guard.RequiredId(releaseId, "Release id"),
            Guard.RequiredId(titleId, "Title id"),
            Guard.RequiredId(recordingVersionId, "Recording version id"),
            position,
            now);

    public void Update(
        Guid titleId, Guid recordingVersionId, int position, DateTimeOffset now)
    {
        TitleId = Guard.RequiredId(titleId, "Title id");
        RecordingVersionId =
            Guard.RequiredId(recordingVersionId, "Recording version id");
        Position = ReleaseMedium.RequirePosition(position);
        UpdatedAt = now;
    }

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The track is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The track is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }
}

/// <summary>
/// Pure association between a Track and one of its explicit Artists
/// (Q11). Independent from RecordingArtist; hard-deleted when removed
/// (P1-A), with history preserved by the audit log.
/// </summary>
public sealed class TrackArtist
{
    private TrackArtist()
    {
    }

    private TrackArtist(
        Guid trackId, Guid artistId, int? displayPosition, DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        TrackId = trackId;
        ArtistId = artistId;
        DisplayPosition = RecordingArtist.RequireDisplayPosition(displayPosition);
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid TrackId { get; private set; }

    public Guid ArtistId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointArtist(Guid artistId, DateTimeOffset now)
    {
        ArtistId = Guard.RequiredId(artistId, "Artist id");
        UpdatedAt = now;
    }

    public int? DisplayPosition { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static TrackArtist Create(
        Guid trackId, Guid artistId, int? displayPosition, DateTimeOffset now) =>
        new(
            Guard.RequiredId(trackId, "Track id"),
            Guard.RequiredId(artistId, "Artist id"),
            displayPosition,
            now);

    public void SetDisplayPosition(int? displayPosition, DateTimeOffset now)
    {
        DisplayPosition = RecordingArtist.RequireDisplayPosition(displayPosition);
        UpdatedAt = now;
    }
}
