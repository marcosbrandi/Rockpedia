using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>One seed entry for the administered activity-type catalog (P1-D).</summary>
public sealed record PersonActivityTypeSeed(string Code, string Name);

/// <summary>Admin-managed activity-type catalog (P1-D), seeded with
/// performing, songwriting, recording, production and other.</summary>
public sealed class PersonActivityType
{
    private PersonActivityType()
    {
    }

    private PersonActivityType(string code, string name, DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        Code = code;
        Name = name;
        IsActive = true;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static IReadOnlyList<PersonActivityTypeSeed> Seeds { get; } =
    [
        new("performing", "Performing"),
        new("songwriting", "Songwriting"),
        new("recording", "Recording"),
        new("production", "Production"),
        new("other", "Other"),
    ];

    public static PersonActivityType Create(string code, string name, DateTimeOffset now) =>
        new(
            NormalizeCode(code),
            Guard.RequiredText(name, "Activity type name"),
            now);

    public void Rename(string name, DateTimeOffset now)
    {
        Name = Guard.RequiredText(name, "Activity type name");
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
            throw new DomainException("The activity type is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The activity type is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }

    private static string NormalizeCode(string code)
    {
        var value = Guard.RequiredText(code, "Activity type code").ToLowerInvariant();
        if (value.Any(c => !(char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '_'))
            || value.StartsWith('_')
            || value.EndsWith('_')
            || value.Contains("__", StringComparison.Ordinal))
        {
            throw new DomainException(
                "Activity type code must be lowercase snake_case " +
                "(letters, digits and single underscores).");
        }

        return value;
    }
}

/// <summary>
/// One activity period of a Person (P1-D). Explicit <see cref="IsOngoing"/>
/// keeps "end unknown" distinct from "ongoing"; overlaps are allowed and
/// Q6 chronology problems warn, never block.
/// </summary>
public sealed class PersonActivityPeriod
{
    private PersonActivityPeriod()
    {
    }

    private PersonActivityPeriod(
        Guid personId,
        Guid? activityTypeId,
        PartialDate? startDate,
        PartialDate? endDate,
        bool isOngoing,
        string? note,
        DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        PersonId = personId;
        ActivityTypeId = activityTypeId;
        StartDate = startDate;
        EndDate = endDate;
        IsOngoing = isOngoing;
        Note = note;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid PersonId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointPerson(Guid personId, DateTimeOffset now)
    {
        PersonId = Guard.RequiredId(personId, "Person id");
        UpdatedAt = now;
    }

    public Guid? ActivityTypeId { get; private set; }

    public PartialDate? StartDate { get; private set; }

    public PartialDate? EndDate { get; private set; }

    public bool IsOngoing { get; private set; }

    public string? Note { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public bool HasDefiniteChronologyWarning =>
        StartDate is not null && EndDate is not null && EndDate.IsDefinitelyBefore(StartDate);

    public static PersonActivityPeriod Create(
        Guid personId,
        Guid? activityTypeId,
        PartialDate? startDate,
        PartialDate? endDate,
        bool isOngoing,
        string? note,
        DateTimeOffset now)
    {
        RequireOngoingShape(isOngoing, endDate);
        return new PersonActivityPeriod(
            Guard.RequiredId(personId, "Person id"),
            activityTypeId is null
                ? null
                : Guard.RequiredId(activityTypeId.Value, "Activity type id"),
            startDate,
            endDate,
            isOngoing,
            string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            now);
    }

    public void Update(
        Guid? activityTypeId,
        PartialDate? startDate,
        PartialDate? endDate,
        bool isOngoing,
        string? note,
        DateTimeOffset now)
    {
        RequireOngoingShape(isOngoing, endDate);
        ActivityTypeId = activityTypeId is null
            ? null
            : Guard.RequiredId(activityTypeId.Value, "Activity type id");
        StartDate = startDate;
        EndDate = endDate;
        IsOngoing = isOngoing;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        UpdatedAt = now;
    }

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The activity period is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The activity period is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }

    private static void RequireOngoingShape(bool isOngoing, PartialDate? endDate)
    {
        if (isOngoing && endDate is not null)
        {
            throw new DomainException(
                "An ongoing activity period must not have an end date.");
        }
    }
}

/// <summary>
/// A default Role template for a Person (P1-D): a suggestion only, never a
/// factual assertion and never creating relationships automatically. No
/// context column; deactivated Roles stop being suggested while rows are
/// preserved.
/// </summary>
public sealed class PersonDefaultRole
{
    private PersonDefaultRole()
    {
    }

    private PersonDefaultRole(
        Guid personId, Guid roleId, int? displayOrder, DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        PersonId = personId;
        RoleId = roleId;
        DisplayOrder = displayOrder;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid PersonId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointPerson(Guid personId, DateTimeOffset now)
    {
        PersonId = Guard.RequiredId(personId, "Person id");
        UpdatedAt = now;
    }

    public Guid RoleId { get; private set; }

    public int? DisplayOrder { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static PersonDefaultRole Create(
        Guid personId, Guid roleId, int? displayOrder, DateTimeOffset now)
    {
        if (displayOrder is <= 0)
        {
            throw new DomainException(
                "Default role display order must be greater than zero.");
        }

        return new PersonDefaultRole(
            Guard.RequiredId(personId, "Person id"),
            Guard.RequiredId(roleId, "Role id"),
            displayOrder,
            now);
    }

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The default role is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The default role is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }
}
