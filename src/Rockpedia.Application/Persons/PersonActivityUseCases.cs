using System.Text.Json;
using Rockpedia.Application.Common;
using Rockpedia.Application.Roles;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.Persons;

public sealed record PersonActivityTypeResult(
    Guid Id, string Code, string Name, bool IsActive, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static PersonActivityTypeResult From(PersonActivityType type) => new(
        type.Id, type.Code, type.Name, type.IsActive, type.IsDeleted,
        type.CreatedAt, type.UpdatedAt);
}

public sealed record PersonActivityPeriodResult(
    Guid Id, Guid PersonId, Guid? ActivityTypeId,
    PartialDateResult? StartDate, PartialDateResult? EndDate, bool IsOngoing,
    string? Note, bool HasChronologyWarning, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static PersonActivityPeriodResult From(PersonActivityPeriod period) => new(
        period.Id, period.PersonId, period.ActivityTypeId,
        PartialDateResult.From(period.StartDate),
        PartialDateResult.From(period.EndDate), period.IsOngoing, period.Note,
        period.HasDefiniteChronologyWarning, period.IsDeleted,
        period.CreatedAt, period.UpdatedAt);
}

public sealed record PersonDefaultRoleResult(
    Guid Id, Guid PersonId, Guid RoleId, string RoleCanonicalName,
    int? DisplayOrder, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record CreatePersonActivityTypeCommand(
    ActorContext Actor, string Code, string Name);
public sealed record RenamePersonActivityTypeCommand(
    ActorContext Actor, Guid ActivityTypeId, string Name);
public sealed record ActivatePersonActivityTypeCommand(
    ActorContext Actor, Guid ActivityTypeId);
public sealed record DeactivatePersonActivityTypeCommand(
    ActorContext Actor, Guid ActivityTypeId);
public sealed record SoftDeletePersonActivityTypeCommand(
    ActorContext Actor, Guid ActivityTypeId);
public sealed record RestorePersonActivityTypeCommand(
    ActorContext Actor, Guid ActivityTypeId);
public sealed record ListPersonActivityTypesQuery(
    ActorContext? Actor, bool IncludeDeleted = false);

public sealed record AddPersonActivityPeriodCommand(
    ActorContext Actor, Guid PersonId, Guid? ActivityTypeId,
    PartialDateInput? StartDate, PartialDateInput? EndDate, bool IsOngoing,
    string? Note);
public sealed record UpdatePersonActivityPeriodCommand(
    ActorContext Actor, Guid ActivityPeriodId, Guid? ActivityTypeId,
    PartialDateInput? StartDate, PartialDateInput? EndDate, bool IsOngoing,
    string? Note);
public sealed record SoftDeletePersonActivityPeriodCommand(
    ActorContext Actor, Guid ActivityPeriodId);
public sealed record RestorePersonActivityPeriodCommand(
    ActorContext Actor, Guid ActivityPeriodId);
public sealed record ListPersonActivityPeriodsQuery(ActorContext? Actor, Guid PersonId);

public sealed record AddPersonDefaultRoleCommand(
    ActorContext Actor, Guid PersonId, Guid RoleId, int? DisplayOrder);
public sealed record RemovePersonDefaultRoleCommand(
    ActorContext Actor, Guid PersonId, Guid RoleId);
public sealed record ListPersonDefaultRolesQuery(ActorContext? Actor, Guid PersonId);

public interface IPersonActivityStore
{
    Task<PersonActivityType?> FindTypeByIdAsync(
        Guid activityTypeId, bool includeDeleted, CancellationToken cancellationToken);
    void AddType(PersonActivityType type);
    Task<IReadOnlyList<PersonActivityType>> ListTypesAsync(
        bool includeInactive, CancellationToken cancellationToken, bool includeDeleted = false);
    Task<PersonActivityPeriod?> FindPeriodByIdAsync(
        Guid periodId, bool includeDeleted, CancellationToken cancellationToken);
    void AddPeriod(PersonActivityPeriod period);
    Task<IReadOnlyList<PersonActivityPeriod>> ListPeriodsByPersonAsync(
        Guid personId, CancellationToken cancellationToken);
    Task<PersonDefaultRole?> FindDefaultRoleAsync(
        Guid personId, Guid roleId, bool includeDeleted,
        CancellationToken cancellationToken);
    void AddDefaultRole(PersonDefaultRole defaultRole);
    Task<IReadOnlyList<PersonDefaultRole>> ListDefaultRolesByPersonAsync(
        Guid personId, CancellationToken cancellationToken);
}

internal static class PersonActivitySnapshot
{
    public static string Serialize(PersonActivityType type) => JsonSerializer.Serialize(new
    {
        id = type.Id, code = type.Code, name = type.Name, isActive = type.IsActive,
        isDeleted = type.IsDeleted, createdAt = type.CreatedAt, updatedAt = type.UpdatedAt,
    });

    public static string Serialize(PersonActivityPeriod period) =>
        JsonSerializer.Serialize(new
        {
            id = period.Id, personId = period.PersonId,
            activityTypeId = period.ActivityTypeId,
            startDate = period.StartDate?.Value,
            startDatePrecision = period.StartDate?.PrecisionStorageValue,
            endDate = period.EndDate?.Value,
            endDatePrecision = period.EndDate?.PrecisionStorageValue,
            isOngoing = period.IsOngoing, note = period.Note,
            isDeleted = period.IsDeleted,
            createdAt = period.CreatedAt, updatedAt = period.UpdatedAt,
        });

    public static string Serialize(PersonDefaultRole defaultRole) =>
        JsonSerializer.Serialize(new
        {
            id = defaultRole.Id, personId = defaultRole.PersonId,
            roleId = defaultRole.RoleId, displayOrder = defaultRole.DisplayOrder,
            isDeleted = defaultRole.IsDeleted,
            createdAt = defaultRole.CreatedAt, updatedAt = defaultRole.UpdatedAt,
        });
}

/// <summary>
/// Activity periods and DefaultRoles (P1-D). Periods may overlap; ongoing
/// is explicit; DefaultRoles are templates only and never create facts.
/// </summary>
public sealed class PersonActivityCommandHandlers(
    IPersonActivityStore activityStore,
    IPersonStore personStore,
    IRoleStore roleStore,
    ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<UseCaseResult<PersonActivityTypeResult>> HandleAsync(
        CreatePersonActivityTypeCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return Forbidden<PersonActivityTypeResult>();
        }

        PersonActivityType type;
        try
        {
            type = PersonActivityType.Create(
                command.Code, command.Name, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<PersonActivityTypeResult>.ValidationFailed(
                exception.Message);
        }

        var existing = await activityStore.ListTypesAsync(
            includeInactive: true, cancellationToken);
        if (existing.Any(other => other.Code == type.Code))
        {
            return UseCaseResult<PersonActivityTypeResult>.Conflict(
                "A live activity type with this code already exists.");
        }

        activityStore.AddType(type);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(),
            nameof(PersonActivityType), type.Id, "create", beforeJson: null,
            PersonActivitySnapshot.Serialize(type),
            () => PersonActivityTypeResult.From(type), cancellationToken);
    }

    public Task<UseCaseResult<PersonActivityTypeResult>> HandleAsync(
        RenamePersonActivityTypeCommand command, CancellationToken cancellationToken) =>
        ExecuteTypeAsync(command.Actor, command.ActivityTypeId, "rename",
            (type, now) => type.Rename(command.Name, now), cancellationToken);

    public Task<UseCaseResult<PersonActivityTypeResult>> HandleAsync(
        ActivatePersonActivityTypeCommand command, CancellationToken cancellationToken) =>
        ExecuteTypeAsync(command.Actor, command.ActivityTypeId, "activate",
            (type, now) => type.Activate(now), cancellationToken);

    public Task<UseCaseResult<PersonActivityTypeResult>> HandleAsync(
        DeactivatePersonActivityTypeCommand command,
        CancellationToken cancellationToken) =>
        ExecuteTypeAsync(command.Actor, command.ActivityTypeId, "deactivate",
            (type, now) => type.Deactivate(now), cancellationToken);

    public Task<UseCaseResult<PersonActivityTypeResult>> HandleAsync(
        SoftDeletePersonActivityTypeCommand command,
        CancellationToken cancellationToken) =>
        ExecuteTypeAsync(command.Actor, command.ActivityTypeId, "soft_delete",
            (type, now) => type.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<PersonActivityTypeResult>> HandleAsync(
        RestorePersonActivityTypeCommand command, CancellationToken cancellationToken) =>
        ExecuteTypeAsync(command.Actor, command.ActivityTypeId, "restore",
            (type, now) => type.Restore(now), cancellationToken);

    public async Task<UseCaseResult<PersonActivityPeriodResult>> HandleAsync(
        AddPersonActivityPeriodCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return Forbidden<PersonActivityPeriodResult>();
        }

        var person = await personStore.FindByIdAsync(
            command.PersonId, includeDeleted: false, cancellationToken);
        if (person is null)
        {
            return UseCaseResult<PersonActivityPeriodResult>.NotFound(
                "Person not found.");
        }

        var typeError = await ValidateActivityTypeAsync(
            command.ActivityTypeId, cancellationToken);
        if (typeError is not null)
        {
            return typeError;
        }

        PersonActivityPeriod period;
        try
        {
            period = PersonActivityPeriod.Create(
                command.PersonId, command.ActivityTypeId,
                command.StartDate?.ToPartialDate(), command.EndDate?.ToPartialDate(),
                command.IsOngoing, command.Note, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<PersonActivityPeriodResult>.ValidationFailed(
                exception.Message);
        }

        activityStore.AddPeriod(period);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(),
            nameof(PersonActivityPeriod), period.Id, "create", beforeJson: null,
            PersonActivitySnapshot.Serialize(period),
            () => PersonActivityPeriodResult.From(period), cancellationToken);
    }

    public async Task<UseCaseResult<PersonActivityPeriodResult>> HandleAsync(
        UpdatePersonActivityPeriodCommand command, CancellationToken cancellationToken)
    {
        if (command.Actor.IsAdmin)
        {
            var typeError = await ValidateActivityTypeAsync(
                command.ActivityTypeId, cancellationToken);
            if (typeError is not null)
            {
                return typeError;
            }
        }

        return await ExecutePeriodAsync(command.Actor, command.ActivityPeriodId, "update",
            (period, now) => period.Update(
                command.ActivityTypeId,
                command.StartDate?.ToPartialDate(), command.EndDate?.ToPartialDate(),
                command.IsOngoing, command.Note, now),
            cancellationToken);
    }

    public Task<UseCaseResult<PersonActivityPeriodResult>> HandleAsync(
        SoftDeletePersonActivityPeriodCommand command,
        CancellationToken cancellationToken) =>
        ExecutePeriodAsync(command.Actor, command.ActivityPeriodId, "soft_delete",
            (period, now) => period.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<PersonActivityPeriodResult>> HandleAsync(
        RestorePersonActivityPeriodCommand command,
        CancellationToken cancellationToken) =>
        ExecutePeriodAsync(command.Actor, command.ActivityPeriodId, "restore",
            (period, now) => period.Restore(now), cancellationToken);

    public async Task<UseCaseResult<PersonDefaultRoleResult>> HandleAsync(
        AddPersonDefaultRoleCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return Forbidden<PersonDefaultRoleResult>();
        }

        var person = await personStore.FindByIdAsync(
            command.PersonId, includeDeleted: false, cancellationToken);
        if (person is null)
        {
            return UseCaseResult<PersonDefaultRoleResult>.NotFound("Person not found.");
        }

        var role = await roleStore.FindByIdAsync(
            command.RoleId, includeDeleted: false, cancellationToken);
        if (role is null)
        {
            return UseCaseResult<PersonDefaultRoleResult>.NotFound("Role not found.");
        }

        var existing = await activityStore.FindDefaultRoleAsync(
            command.PersonId, command.RoleId,
            includeDeleted: true, cancellationToken);
        var now = timeProvider.GetUtcNow();
        PersonDefaultRole defaultRole;
        string? beforeJson = null;
        if (existing is not null && !existing.IsDeleted)
        {
            return UseCaseResult<PersonDefaultRoleResult>.Conflict(
                "The role is already a default role for this person.");
        }

        try
        {
            if (existing is not null)
            {
                beforeJson = PersonActivitySnapshot.Serialize(existing);
                existing.Restore(now);
                defaultRole = existing;
            }
            else
            {
                defaultRole = PersonDefaultRole.Create(
                    command.PersonId, command.RoleId, command.DisplayOrder, now);
                activityStore.AddDefaultRole(defaultRole);
            }
        }
        catch (DomainException exception)
        {
            return UseCaseResult<PersonDefaultRoleResult>.ValidationFailed(
                exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(PersonDefaultRole), defaultRole.Id,
            "add_default_role", beforeJson,
            PersonActivitySnapshot.Serialize(defaultRole),
            () => ToDefaultRoleResult(defaultRole, role), cancellationToken);
    }

    public async Task<UseCaseResult<PersonDefaultRoleResult>> HandleAsync(
        RemovePersonDefaultRoleCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return Forbidden<PersonDefaultRoleResult>();
        }

        var existing = await activityStore.FindDefaultRoleAsync(
            command.PersonId, command.RoleId,
            includeDeleted: false, cancellationToken);
        if (existing is null)
        {
            return UseCaseResult<PersonDefaultRoleResult>.NotFound(
                "Default role not found.");
        }

        var beforeJson = PersonActivitySnapshot.Serialize(existing);
        existing.SoftDelete(timeProvider.GetUtcNow());
        var role = await roleStore.FindByIdAsync(
            command.RoleId, includeDeleted: true, cancellationToken);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(),
            nameof(PersonDefaultRole), existing.Id, "remove_default_role", beforeJson,
            PersonActivitySnapshot.Serialize(existing),
            () => ToDefaultRoleResult(existing, role), cancellationToken);
    }

    internal static PersonDefaultRoleResult ToDefaultRoleResult(
        PersonDefaultRole defaultRole, Role? role) => new(
        defaultRole.Id, defaultRole.PersonId, defaultRole.RoleId,
        role?.CanonicalName ?? string.Empty, defaultRole.DisplayOrder,
        defaultRole.IsDeleted, defaultRole.CreatedAt, defaultRole.UpdatedAt);

    private static UseCaseResult<T> Forbidden<T>() =>
        UseCaseResult<T>.Forbidden("Only an Admin can change catalog records.");

    private async Task<UseCaseResult<PersonActivityPeriodResult>?>
        ValidateActivityTypeAsync(Guid? activityTypeId,
            CancellationToken cancellationToken)
    {
        if (activityTypeId is null)
        {
            return null;
        }

        var type = await activityStore.FindTypeByIdAsync(
            activityTypeId.Value, includeDeleted: false, cancellationToken);
        if (type is null)
        {
            return UseCaseResult<PersonActivityPeriodResult>.NotFound(
                "Activity type not found.");
        }

        return type.IsActive
            ? null
            : UseCaseResult<PersonActivityPeriodResult>.ValidationFailed(
                "The activity type is inactive and cannot be assigned.");
    }

    private async Task<UseCaseResult<PersonActivityTypeResult>> ExecuteTypeAsync(
        ActorContext actor, Guid activityTypeId, string operation,
        Action<PersonActivityType, DateTimeOffset> mutate,
        CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(),
                nameof(PersonActivityType), activityTypeId, operation,
                "Forbidden: Admin required.", cancellationToken);
            return Forbidden<PersonActivityTypeResult>();
        }

        var type = await activityStore.FindTypeByIdAsync(
            activityTypeId, includeDeleted: true, cancellationToken);
        if (type is null)
        {
            return UseCaseResult<PersonActivityTypeResult>.NotFound(
                "Activity type not found.");
        }

        if (operation == "restore")
        {
            var conflict = (await activityStore.ListTypesAsync(
                    includeInactive: true, cancellationToken))
                .FirstOrDefault(item => item.Id != type.Id &&
                    string.Equals(item.Code, type.Code, StringComparison.OrdinalIgnoreCase));
            if (conflict is not null)
            {
                return UseCaseResult<PersonActivityTypeResult>.Conflict(
                    "A live activity type with the same code already exists.");
            }
        }

        var beforeJson = PersonActivitySnapshot.Serialize(type);
        try
        {
            mutate(type, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<PersonActivityTypeResult>.ValidationFailed(
                exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(PersonActivityType),
            type.Id, operation, beforeJson, PersonActivitySnapshot.Serialize(type),
            () => PersonActivityTypeResult.From(type), cancellationToken);
    }

    private async Task<UseCaseResult<PersonActivityPeriodResult>> ExecutePeriodAsync(
        ActorContext actor, Guid periodId, string operation,
        Action<PersonActivityPeriod, DateTimeOffset> mutate,
        CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(),
                nameof(PersonActivityPeriod), periodId, operation,
                "Forbidden: Admin required.", cancellationToken);
            return Forbidden<PersonActivityPeriodResult>();
        }

        var period = await activityStore.FindPeriodByIdAsync(
            periodId, includeDeleted: true, cancellationToken);
        if (period is null)
        {
            return UseCaseResult<PersonActivityPeriodResult>.NotFound(
                "Activity period not found.");
        }

        var beforeJson = PersonActivitySnapshot.Serialize(period);
        try
        {
            mutate(period, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<PersonActivityPeriodResult>.ValidationFailed(
                exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(),
            nameof(PersonActivityPeriod), period.Id, operation, beforeJson,
            PersonActivitySnapshot.Serialize(period),
            () => PersonActivityPeriodResult.From(period), cancellationToken);
    }
}

public sealed class PersonActivityQueryHandlers(
    IPersonActivityStore activityStore, IPersonStore personStore, IRoleStore roleStore)
{
    public async Task<UseCaseResult<IReadOnlyList<PersonActivityTypeResult>>> HandleAsync(
        ListPersonActivityTypesQuery query, CancellationToken cancellationToken)
    {
        var types = await activityStore.ListTypesAsync(
            includeInactive: query.Actor?.IsAdmin == true, cancellationToken,
            includeDeleted: query.Actor?.IsAdmin == true && query.IncludeDeleted);
        return UseCaseResult<IReadOnlyList<PersonActivityTypeResult>>.Success(
            types.Select(PersonActivityTypeResult.From).ToList());
    }

    public async Task<UseCaseResult<IReadOnlyList<PersonActivityPeriodResult>>> HandleAsync(
        ListPersonActivityPeriodsQuery query, CancellationToken cancellationToken)
    {
        var person = await personStore.FindByIdAsync(
            query.PersonId, includeDeleted: false, cancellationToken);
        if (person is null ||
            (query.Actor?.IsAdmin != true && person.Status != CatalogStatus.Published))
        {
            return UseCaseResult<IReadOnlyList<PersonActivityPeriodResult>>.NotFound(
                "Person not found.");
        }

        var periods = await activityStore.ListPeriodsByPersonAsync(
            query.PersonId, cancellationToken);
        return UseCaseResult<IReadOnlyList<PersonActivityPeriodResult>>.Success(
            periods.Select(PersonActivityPeriodResult.From).ToList());
    }

    /// <summary>
    /// Default-role templates. Deactivated Roles stop being suggested
    /// (P1-D): the public list omits them, Admin still sees the rows.
    /// </summary>
    public async Task<UseCaseResult<IReadOnlyList<PersonDefaultRoleResult>>> HandleAsync(
        ListPersonDefaultRolesQuery query, CancellationToken cancellationToken)
    {
        var isAdmin = query.Actor?.IsAdmin == true;
        var person = await personStore.FindByIdAsync(
            query.PersonId, includeDeleted: false, cancellationToken);
        if (person is null || (!isAdmin && person.Status != CatalogStatus.Published))
        {
            return UseCaseResult<IReadOnlyList<PersonDefaultRoleResult>>.NotFound(
                "Person not found.");
        }

        var defaultRoles = await activityStore.ListDefaultRolesByPersonAsync(
            query.PersonId, cancellationToken);
        var roles = await roleStore.ListAsync(
            includeInactive: true, cancellationToken);
        var rolesById = roles.ToDictionary(role => role.Id);
        var items = defaultRoles
            .Where(defaultRole => isAdmin ||
                (rolesById.TryGetValue(defaultRole.RoleId, out var role) &&
                 role.IsActive))
            .Select(defaultRole => PersonActivityCommandHandlers.ToDefaultRoleResult(
                defaultRole, rolesById.GetValueOrDefault(defaultRole.RoleId)))
            .ToList();
        return UseCaseResult<IReadOnlyList<PersonDefaultRoleResult>>.Success(items);
    }
}
