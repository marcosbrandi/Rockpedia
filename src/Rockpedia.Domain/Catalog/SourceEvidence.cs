using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>Kind of bibliographic source (owner-approved design,
/// 2026-12-13: book, website, liner notes, interview, other).</summary>
public enum SourceType
{
    Book,
    Website,
    LinerNotes,
    Interview,
    Other,
}

public static class SourceTypeExtensions
{
    public static string ToStorageValue(this SourceType type) => type switch
    {
        SourceType.Book => "book",
        SourceType.Website => "website",
        SourceType.LinerNotes => "liner_notes",
        SourceType.Interview => "interview",
        SourceType.Other => "other",
        _ => throw new DomainException($"Unknown source type '{type}'."),
    };

    public static SourceType ParseSourceType(string value) =>
        value.Trim().ToLowerInvariant() switch
        {
            "book" => SourceType.Book,
            "website" => SourceType.Website,
            "liner_notes" => SourceType.LinerNotes,
            "interview" => SourceType.Interview,
            "other" => SourceType.Other,
            _ => throw new DomainException(
                $"Unknown source type '{value}'. Use 'book', 'website', " +
                "'liner_notes', 'interview' or 'other'."),
        };
}

/// <summary>
/// Administered catalog of bibliographic sources (owner-approved design,
/// 2026-12-13). Like the other administered catalogs it has no
/// Draft/Published/Archived lifecycle: it is deactivated with
/// <see cref="IsActive"/> instead. Deactivating a source hides its
/// evidence from public reads without deleting the provenance record.
/// </summary>
public sealed class Source
{
    public const int TitleMaxLength = 500;
    public const int AuthorOrPublisherMaxLength = 200;
    public const int UrlMaxLength = 2000;
    public const int MinYear = 1000;
    public const int MaxYear = 2100;

    private Source()
    {
    }

    private Source(
        string title,
        SourceType type,
        string? authorOrPublisher,
        int? year,
        string? url,
        DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        Title = title;
        Type = type;
        AuthorOrPublisher = authorOrPublisher;
        Year = year;
        Url = url;
        IsActive = true;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public SourceType Type { get; private set; }

    /// <summary>Author for a book/interview, publisher for liner notes,
    /// site owner for a website; optional.</summary>
    public string? AuthorOrPublisher { get; private set; }

    public int? Year { get; private set; }

    public string? Url { get; private set; }

    public bool IsActive { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Source Create(
        string title,
        SourceType type,
        string? authorOrPublisher,
        int? year,
        string? url,
        DateTimeOffset now) =>
        new(
            NormalizeTitle(title),
            type,
            DescriptiveText.OptionalShortText(
                authorOrPublisher, "Author or publisher", AuthorOrPublisherMaxLength),
            ValidateYear(year),
            NormalizeUrl(url),
            now);

    public void Update(
        string title,
        SourceType type,
        string? authorOrPublisher,
        int? year,
        string? url,
        DateTimeOffset now)
    {
        Title = NormalizeTitle(title);
        Type = type;
        AuthorOrPublisher = DescriptiveText.OptionalShortText(
            authorOrPublisher, "Author or publisher", AuthorOrPublisherMaxLength);
        Year = ValidateYear(year);
        Url = NormalizeUrl(url);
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
            throw new DomainException("The source is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The source is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }

    private static string NormalizeTitle(string title)
    {
        var value = Guard.RequiredText(title, "Source title");
        if (value.Length > TitleMaxLength)
        {
            throw new DomainException(
                $"Source title must be at most {TitleMaxLength} characters.");
        }

        return value;
    }

    private static int? ValidateYear(int? year)
    {
        if (year is not null && (year < MinYear || year > MaxYear))
        {
            throw new DomainException(
                $"Source year must be between {MinYear} and {MaxYear}.");
        }

        return year;
    }

    private static string? NormalizeUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        var value = url.Trim();
        if (value.Length > UrlMaxLength)
        {
            throw new DomainException(
                $"Source URL must be at most {UrlMaxLength} characters.");
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new DomainException(
                "Source URL must be an absolute http or https URL.");
        }

        return value;
    }
}

/// <summary>Catalog fact an evidence row supports (owner-approved design,
/// 2026-12-13): line-up membership, Title/Song/Recording credit, or a
/// person activity period.</summary>
public enum EvidenceTargetType
{
    LineUpMember,
    TitleCredit,
    SongCredit,
    RecordingCredit,
    PersonActivityPeriod,
}

public static class EvidenceTargetTypeExtensions
{
    public static string ToStorageValue(this EvidenceTargetType targetType) =>
        targetType switch
        {
            EvidenceTargetType.LineUpMember => "line_up_member",
            EvidenceTargetType.TitleCredit => "title_credit",
            EvidenceTargetType.SongCredit => "song_credit",
            EvidenceTargetType.RecordingCredit => "recording_credit",
            EvidenceTargetType.PersonActivityPeriod => "person_activity_period",
            _ => throw new DomainException(
                $"Unknown evidence target type '{targetType}'."),
        };

    public static EvidenceTargetType ParseEvidenceTargetType(string value) =>
        value.Trim().ToLowerInvariant() switch
        {
            "line_up_member" => EvidenceTargetType.LineUpMember,
            "title_credit" => EvidenceTargetType.TitleCredit,
            "song_credit" => EvidenceTargetType.SongCredit,
            "recording_credit" => EvidenceTargetType.RecordingCredit,
            "person_activity_period" => EvidenceTargetType.PersonActivityPeriod,
            _ => throw new DomainException(
                $"Unknown evidence target type '{value}'. Use 'line_up_member', " +
                "'title_credit', 'song_credit', 'recording_credit' or " +
                "'person_activity_period'."),
        };
}

/// <summary>
/// Provenance link between a <see cref="Source"/> and one catalog fact.
/// Exactly one target foreign key is set, enforced in the domain and by a
/// database check constraint, so every fact keeps real referential
/// integrity (same shape as Comment). Evidence is optional everywhere:
/// no fact is blocked for lack of a source. Removal is a soft-delete.
/// </summary>
public sealed class Evidence
{
    public const int NoteMaxLength = 1000;
    public const int LocatorMaxLength = 200;

    private Evidence()
    {
    }

    private Evidence(
        Guid sourceId,
        Guid? lineUpMemberId,
        Guid? titleCreditId,
        Guid? songCreditId,
        Guid? recordingCreditId,
        Guid? personActivityPeriodId,
        string? note,
        string? locator,
        DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        SourceId = sourceId;
        LineUpMemberId = lineUpMemberId;
        TitleCreditId = titleCreditId;
        SongCreditId = songCreditId;
        RecordingCreditId = recordingCreditId;
        PersonActivityPeriodId = personActivityPeriodId;
        Note = note;
        Locator = locator;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid SourceId { get; private set; }

    public Guid? LineUpMemberId { get; private set; }

    public Guid? TitleCreditId { get; private set; }

    public Guid? SongCreditId { get; private set; }

    public Guid? RecordingCreditId { get; private set; }

    public Guid? PersonActivityPeriodId { get; private set; }

    /// <summary>Optional free-text note about what the source supports.</summary>
    public string? Note { get; private set; }

    /// <summary>Optional location inside the source: page, track,
    /// timestamp, chapter, and so on.</summary>
    public string? Locator { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public EvidenceTargetType TargetType =>
        LineUpMemberId is not null
            ? EvidenceTargetType.LineUpMember
            : TitleCreditId is not null
                ? EvidenceTargetType.TitleCredit
                : SongCreditId is not null
                    ? EvidenceTargetType.SongCredit
                    : RecordingCreditId is not null
                        ? EvidenceTargetType.RecordingCredit
                        : EvidenceTargetType.PersonActivityPeriod;

    public Guid TargetId =>
        LineUpMemberId ?? TitleCreditId ?? SongCreditId ??
        RecordingCreditId ?? PersonActivityPeriodId ?? Guid.Empty;

    /// <summary>Record merge: when the cited fact is deduplicated into a
    /// surviving fact of the same kind, the citation follows it.</summary>
    public void RepointTarget(Guid targetId, DateTimeOffset now)
    {
        Guard.RequiredId(targetId, "Evidence target id");
        if (LineUpMemberId is not null) { LineUpMemberId = targetId; }
        else if (TitleCreditId is not null) { TitleCreditId = targetId; }
        else if (SongCreditId is not null) { SongCreditId = targetId; }
        else if (RecordingCreditId is not null) { RecordingCreditId = targetId; }
        else { PersonActivityPeriodId = targetId; }
        UpdatedAt = now;
    }

    public static Evidence Create(
        Guid sourceId,
        EvidenceTargetType targetType,
        Guid targetId,
        string? note,
        string? locator,
        DateTimeOffset now)
    {
        Guard.RequiredId(sourceId, "Source id");
        Guard.RequiredId(targetId, "Evidence target id");
        return new Evidence(
            sourceId,
            targetType == EvidenceTargetType.LineUpMember ? targetId : null,
            targetType == EvidenceTargetType.TitleCredit ? targetId : null,
            targetType == EvidenceTargetType.SongCredit ? targetId : null,
            targetType == EvidenceTargetType.RecordingCredit ? targetId : null,
            targetType == EvidenceTargetType.PersonActivityPeriod ? targetId : null,
            NormalizeNote(note),
            DescriptiveText.OptionalShortText(locator, "Locator", LocatorMaxLength),
            now);
    }

    public void Update(string? note, string? locator, DateTimeOffset now)
    {
        EnsureNotDeleted(nameof(Update));
        Note = NormalizeNote(note);
        Locator = DescriptiveText.OptionalShortText(
            locator, "Locator", LocatorMaxLength);
        UpdatedAt = now;
    }

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The evidence is already deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The evidence is not deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }

    private static string? NormalizeNote(string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            return null;
        }

        var value = note.Trim();
        if (value.Length > NoteMaxLength)
        {
            throw new DomainException(
                $"Evidence note must be at most {NoteMaxLength} characters.");
        }

        return value;
    }

    private void EnsureNotDeleted(string operation)
    {
        if (IsDeleted)
        {
            throw new DomainException(
                $"Deleted evidence cannot perform {operation}.");
        }
    }
}
