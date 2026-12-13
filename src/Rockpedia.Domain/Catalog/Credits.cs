using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>
/// Official membership of a Person in one Line-up occurrence: the only
/// official-membership fact in V1 (step 3.1). It carries its own optional
/// Q6 start/end dates, distinct from the formation's dates, so it is an
/// entity with soft-delete rather than a pure association row. A Person
/// occurs at most once in a given Line-up among live rows.
/// </summary>
public sealed class LineUpMember
{
    private LineUpMember()
    {
    }

    private LineUpMember(
        Guid lineUpId,
        Guid personId,
        PartialDate? startDate,
        PartialDate? endDate,
        DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        LineUpId = lineUpId;
        PersonId = personId;
        StartDate = startDate;
        EndDate = endDate;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid LineUpId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointLineUp(Guid lineUpId, DateTimeOffset now)
    {
        LineUpId = Guard.RequiredId(lineUpId, "Line-up id");
        UpdatedAt = now;
    }

    public Guid PersonId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointPerson(Guid personId, DateTimeOffset now)
    {
        PersonId = Guard.RequiredId(personId, "Person id");
        UpdatedAt = now;
    }

    public PartialDate? StartDate { get; private set; }

    public PartialDate? EndDate { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Q6 definite chronology inconsistency; a warning, never a blocker.</summary>
    public bool HasDefiniteChronologyWarning =>
        StartDate is not null && EndDate is not null && EndDate.IsDefinitelyBefore(StartDate);

    public static LineUpMember Create(
        Guid lineUpId,
        Guid personId,
        PartialDate? startDate,
        PartialDate? endDate,
        DateTimeOffset now) =>
        new(
            Guard.RequiredId(lineUpId, "Line-up id"),
            Guard.RequiredId(personId, "Person id"),
            startDate,
            endDate,
            now);

    public void SetDates(PartialDate? startDate, PartialDate? endDate, DateTimeOffset now)
    {
        StartDate = startDate;
        EndDate = endDate;
        UpdatedAt = now;
    }

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The line-up member is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The line-up member is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }
}

/// <summary>One Role held by a Line-up member; soft-deleted association row.</summary>
public sealed class LineUpMemberRole
{
    private LineUpMemberRole()
    {
    }

    private LineUpMemberRole(Guid lineUpMemberId, Guid roleId, DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        LineUpMemberId = lineUpMemberId;
        RoleId = roleId;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid LineUpMemberId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointMember(Guid lineUpMemberId, DateTimeOffset now)
    {
        LineUpMemberId = Guard.RequiredId(lineUpMemberId, "Line-up member id");
        UpdatedAt = now;
    }

    public Guid RoleId { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static LineUpMemberRole Create(
        Guid lineUpMemberId, Guid roleId, DateTimeOffset now) =>
        new(
            Guard.RequiredId(lineUpMemberId, "Line-up member id"),
            Guard.RequiredId(roleId, "Role id"),
            now);

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The line-up member role is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The line-up member role is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }
}

/// <summary>
/// Shared shape of Title/Song credits (step 3.1): optional printed name,
/// optional detail and optional display order. Uniqueness is one live row
/// per target + Person + Role + normalized detail, with an empty detail
/// treated as one value; the normalized detail is stored (empty string
/// when absent) so the partial unique index can enforce it.
/// </summary>
public abstract class CreditBase
{
    public const int CreditedAsMaxLength = 200;
    public const int CreditDetailMaxLength = 500;

    protected CreditBase()
    {
    }

    protected CreditBase(
        Guid personId,
        Guid roleId,
        string? creditedAs,
        string? creditDetail,
        int? displayOrder,
        DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        PersonId = personId;
        RoleId = roleId;
        CreditedAs = NormalizeOptional(creditedAs, CreditedAsMaxLength, "Credited as");
        CreditDetail = NormalizeOptional(creditDetail, CreditDetailMaxLength, "Credit detail");
        NormalizedCreditDetail = CreditDetail is null
            ? string.Empty
            : NameNormalization.Normalize(CreditDetail);
        DisplayOrder = RequireDisplayOrder(displayOrder);
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid PersonId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointPerson(Guid personId, DateTimeOffset now)
    {
        PersonId = Guard.RequiredId(personId, "Person id");
        Touch(now);
    }

    public Guid RoleId { get; private set; }

    /// <summary>The name as printed for this credit; not automatically an alias.</summary>
    public string? CreditedAs { get; private set; }

    public string? CreditDetail { get; private set; }

    public string NormalizedCreditDetail { get; private set; } = string.Empty;

    public int? DisplayOrder { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public void UpdateDetails(
        string? creditedAs, string? creditDetail, int? displayOrder, DateTimeOffset now)
    {
        CreditedAs = NormalizeOptional(creditedAs, CreditedAsMaxLength, "Credited as");
        CreditDetail = NormalizeOptional(creditDetail, CreditDetailMaxLength, "Credit detail");
        NormalizedCreditDetail = CreditDetail is null
            ? string.Empty
            : NameNormalization.Normalize(CreditDetail);
        DisplayOrder = RequireDisplayOrder(displayOrder);
        UpdatedAt = now;
    }

    protected void Touch(DateTimeOffset now) => UpdatedAt = now;

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The credit is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The credit is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }

    private static string? NormalizeOptional(string? value, int maxLength, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var collapsed = NameNormalization.CollapseWhitespace(value);
        if (collapsed.Length > maxLength)
        {
            throw new DomainException(
                $"{fieldName} must be at most {maxLength} characters.");
        }

        return collapsed;
    }

    private static int? RequireDisplayOrder(int? displayOrder)
    {
        if (displayOrder is <= 0)
        {
            throw new DomainException("Credit display order must be greater than zero.");
        }

        return displayOrder;
    }
}

/// <summary>General Person/Role participation in a Title (step 3.1).</summary>
public sealed class TitleCredit : CreditBase
{
    private TitleCredit()
    {
    }

    private TitleCredit(
        Guid titleId,
        Guid personId,
        Guid roleId,
        string? creditedAs,
        string? creditDetail,
        int? displayOrder,
        DateTimeOffset createdAt)
        : base(personId, roleId, creditedAs, creditDetail, displayOrder, createdAt)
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

    public static TitleCredit Create(
        Guid titleId,
        Guid personId,
        Guid roleId,
        string? creditedAs,
        string? creditDetail,
        int? displayOrder,
        DateTimeOffset now) =>
        new(
            Guard.RequiredId(titleId, "Title id"),
            Guard.RequiredId(personId, "Person id"),
            Guard.RequiredId(roleId, "Role id"),
            creditedAs,
            creditDetail,
            displayOrder,
            now);
}

/// <summary>
/// Person/Role participation specific to a Song (step 3.1). Composition
/// credits stay on Song; Title and Song credits are independent and are
/// never copied into each other automatically.
/// </summary>
public sealed class SongCredit : CreditBase
{
    private SongCredit()
    {
    }

    private SongCredit(
        Guid songId,
        Guid personId,
        Guid roleId,
        string? creditedAs,
        string? creditDetail,
        int? displayOrder,
        DateTimeOffset createdAt)
        : base(personId, roleId, creditedAs, creditDetail, displayOrder, createdAt)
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

    public static SongCredit Create(
        Guid songId,
        Guid personId,
        Guid roleId,
        string? creditedAs,
        string? creditDetail,
        int? displayOrder,
        DateTimeOffset now) =>
        new(
            Guard.RequiredId(songId, "Song id"),
            Guard.RequiredId(personId, "Person id"),
            Guard.RequiredId(roleId, "Role id"),
            creditedAs,
            creditDetail,
            displayOrder,
            now);
}
