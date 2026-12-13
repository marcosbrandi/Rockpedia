using System.Text.Json;
using Rockpedia.Application.Common;
using Rockpedia.Application.LineUps;
using Rockpedia.Application.Persons;
using Rockpedia.Application.Roles;
using Rockpedia.Application.Songs;
using Rockpedia.Application.Titles;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.Credits;

public sealed record LineUpMemberResult(
    Guid Id, Guid LineUpId, Guid PersonId, string PersonBirthName,
    PartialDateResult? StartDate, PartialDateResult? EndDate,
    bool HasChronologyWarning, IReadOnlyList<Guid> RoleIds, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    string? PersonStatus = null);

public sealed record CreditResult(
    Guid Id, Guid TargetId, Guid PersonId, string PersonBirthName,
    Guid RoleId, string RoleCanonicalName,
    string? CreditedAs, string? CreditDetail, int? DisplayOrder, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    string? PersonStatus = null);

public sealed record AddLineUpMemberCommand(
    ActorContext Actor, Guid LineUpId, Guid PersonId,
    PartialDateInput? StartDate, PartialDateInput? EndDate);
public sealed record SetLineUpMemberDatesCommand(
    ActorContext Actor, Guid LineUpMemberId,
    PartialDateInput? StartDate, PartialDateInput? EndDate);
public sealed record SoftDeleteLineUpMemberCommand(
    ActorContext Actor, Guid LineUpMemberId);
public sealed record RestoreLineUpMemberCommand(
    ActorContext Actor, Guid LineUpMemberId);
public sealed record AddLineUpMemberRoleCommand(
    ActorContext Actor, Guid LineUpMemberId, Guid RoleId);
public sealed record RemoveLineUpMemberRoleCommand(
    ActorContext Actor, Guid LineUpMemberId, Guid RoleId);
public sealed record ListLineUpMembersQuery(ActorContext? Actor, Guid LineUpId);

public sealed record AddTitleCreditCommand(
    ActorContext Actor, Guid TitleId, Guid PersonId, Guid RoleId,
    string? CreditedAs, string? CreditDetail, int? DisplayOrder);
public sealed record AddSongCreditCommand(
    ActorContext Actor, Guid SongId, Guid PersonId, Guid RoleId,
    string? CreditedAs, string? CreditDetail, int? DisplayOrder);
public sealed record UpdateTitleCreditCommand(
    ActorContext Actor, Guid TitleCreditId,
    string? CreditedAs, string? CreditDetail, int? DisplayOrder);
public sealed record UpdateSongCreditCommand(
    ActorContext Actor, Guid SongCreditId,
    string? CreditedAs, string? CreditDetail, int? DisplayOrder);
public sealed record SoftDeleteTitleCreditCommand(ActorContext Actor, Guid TitleCreditId);
public sealed record RestoreTitleCreditCommand(ActorContext Actor, Guid TitleCreditId);
public sealed record SoftDeleteSongCreditCommand(ActorContext Actor, Guid SongCreditId);
public sealed record RestoreSongCreditCommand(ActorContext Actor, Guid SongCreditId);
public sealed record ListTitleCreditsQuery(ActorContext? Actor, Guid TitleId);
public sealed record ListSongCreditsQuery(ActorContext? Actor, Guid SongId);

public interface ICreditStore
{
    Task<LineUpMember?> FindMemberByIdAsync(
        Guid memberId, bool includeDeleted, CancellationToken cancellationToken);
    void AddMember(LineUpMember member);
    Task<IReadOnlyList<LineUpMember>> ListMembersByLineUpAsync(
        Guid lineUpId, CancellationToken cancellationToken);
    Task<LineUpMemberRole?> FindMemberRoleAsync(
        Guid memberId, Guid roleId, bool includeDeleted,
        CancellationToken cancellationToken);
    void AddMemberRole(LineUpMemberRole memberRole);
    Task<IReadOnlyList<LineUpMemberRole>> ListMemberRolesAsync(
        IReadOnlyCollection<Guid> memberIds, CancellationToken cancellationToken);

    Task<TitleCredit?> FindTitleCreditByIdAsync(
        Guid creditId, bool includeDeleted, CancellationToken cancellationToken);
    void AddTitleCredit(TitleCredit credit);
    Task<IReadOnlyList<TitleCredit>> ListTitleCreditsAsync(
        Guid titleId, CancellationToken cancellationToken);

    Task<SongCredit?> FindSongCreditByIdAsync(
        Guid creditId, bool includeDeleted, CancellationToken cancellationToken);
    void AddSongCredit(SongCredit credit);
    Task<IReadOnlyList<SongCredit>> ListSongCreditsAsync(
        Guid songId, CancellationToken cancellationToken);
}

internal static class CreditSnapshot
{
    public static string Serialize(LineUpMember member) => JsonSerializer.Serialize(new
    {
        id = member.Id, lineUpId = member.LineUpId, personId = member.PersonId,
        startDate = member.StartDate?.Value,
        startDatePrecision = member.StartDate?.PrecisionStorageValue,
        endDate = member.EndDate?.Value,
        endDatePrecision = member.EndDate?.PrecisionStorageValue,
        isDeleted = member.IsDeleted,
        createdAt = member.CreatedAt, updatedAt = member.UpdatedAt,
    });

    public static string Serialize(LineUpMemberRole memberRole) =>
        JsonSerializer.Serialize(new
        {
            id = memberRole.Id, lineUpMemberId = memberRole.LineUpMemberId,
            roleId = memberRole.RoleId, isDeleted = memberRole.IsDeleted,
            createdAt = memberRole.CreatedAt, updatedAt = memberRole.UpdatedAt,
        });

    public static string Serialize(TitleCredit credit) => JsonSerializer.Serialize(new
    {
        id = credit.Id, titleId = credit.TitleId, personId = credit.PersonId,
        roleId = credit.RoleId, creditedAs = credit.CreditedAs,
        creditDetail = credit.CreditDetail, displayOrder = credit.DisplayOrder,
        isDeleted = credit.IsDeleted,
        createdAt = credit.CreatedAt, updatedAt = credit.UpdatedAt,
    });

    public static string Serialize(SongCredit credit) => JsonSerializer.Serialize(new
    {
        id = credit.Id, songId = credit.SongId, personId = credit.PersonId,
        roleId = credit.RoleId, creditedAs = credit.CreditedAs,
        creditDetail = credit.CreditDetail, displayOrder = credit.DisplayOrder,
        isDeleted = credit.IsDeleted,
        createdAt = credit.CreatedAt, updatedAt = credit.UpdatedAt,
    });
}

/// <summary>
/// Membership and credit write use cases. Role/context applicability is
/// enforced here (step 3.1): invalid combinations are rejected, credits
/// must be unique per target + Person + Role + normalized detail, and Q6
/// chronology problems warn without blocking.
/// </summary>
public sealed class CreditCommandHandlers(
    ICreditStore creditStore,
    ILineUpStore lineUpStore,
    IPersonStore personStore,
    IRoleStore roleStore,
    ITitleStore titleStore,
    ISongStore songStore,
    ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<UseCaseResult<LineUpMemberResult>> HandleAsync(
        AddLineUpMemberCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return Forbidden<LineUpMemberResult>();
        }

        var lineUp = await lineUpStore.FindByIdAsync(
            command.LineUpId, includeDeleted: false, cancellationToken);
        if (lineUp is null)
        {
            return UseCaseResult<LineUpMemberResult>.NotFound("Line-up not found.");
        }

        var person = await personStore.FindByIdAsync(
            command.PersonId, includeDeleted: false, cancellationToken);
        if (person is null)
        {
            return UseCaseResult<LineUpMemberResult>.NotFound("Person not found.");
        }

        var members = await creditStore.ListMembersByLineUpAsync(
            command.LineUpId, cancellationToken);
        if (members.Any(member => member.PersonId == command.PersonId))
        {
            return UseCaseResult<LineUpMemberResult>.Conflict(
                "The person is already a member of this line-up.");
        }

        LineUpMember member;
        try
        {
            member = LineUpMember.Create(
                command.LineUpId, command.PersonId,
                command.StartDate?.ToPartialDate(), command.EndDate?.ToPartialDate(),
                timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<LineUpMemberResult>.ValidationFailed(exception.Message);
        }

        creditStore.AddMember(member);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(LineUpMember),
            member.Id, "create", beforeJson: null, CreditSnapshot.Serialize(member),
            () => ToMemberResult(member, person, []), cancellationToken);
    }

    public Task<UseCaseResult<LineUpMemberResult>> HandleAsync(
        SetLineUpMemberDatesCommand command, CancellationToken cancellationToken) =>
        ExecuteMemberAsync(command.Actor, command.LineUpMemberId, "set_dates",
            (member, now) => member.SetDates(
                command.StartDate?.ToPartialDate(), command.EndDate?.ToPartialDate(), now),
            cancellationToken);

    public Task<UseCaseResult<LineUpMemberResult>> HandleAsync(
        SoftDeleteLineUpMemberCommand command, CancellationToken cancellationToken) =>
        ExecuteMemberAsync(command.Actor, command.LineUpMemberId, "soft_delete",
            (member, now) => member.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<LineUpMemberResult>> HandleAsync(
        RestoreLineUpMemberCommand command, CancellationToken cancellationToken) =>
        ExecuteMemberAsync(command.Actor, command.LineUpMemberId, "restore",
            (member, now) => member.Restore(now), cancellationToken);

    public async Task<UseCaseResult<LineUpMemberResult>> HandleAsync(
        AddLineUpMemberRoleCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return Forbidden<LineUpMemberResult>();
        }

        var member = await creditStore.FindMemberByIdAsync(
            command.LineUpMemberId, includeDeleted: false, cancellationToken);
        if (member is null)
        {
            return UseCaseResult<LineUpMemberResult>.NotFound("Line-up member not found.");
        }

        var roleError = await ValidateRoleAsync(
            command.RoleId, RoleContextKind.LineUpMember, cancellationToken);
        if (roleError is not null)
        {
            return UseCaseResult<LineUpMemberResult>.ValidationFailed(roleError);
        }

        var existing = await creditStore.FindMemberRoleAsync(
            command.LineUpMemberId, command.RoleId,
            includeDeleted: true, cancellationToken);
        var now = timeProvider.GetUtcNow();
        LineUpMemberRole memberRole;
        string? beforeJson = null;
        if (existing is not null && !existing.IsDeleted)
        {
            return UseCaseResult<LineUpMemberResult>.Conflict(
                "The member already holds this role.");
        }

        if (existing is not null)
        {
            beforeJson = CreditSnapshot.Serialize(existing);
            existing.Restore(now);
            memberRole = existing;
        }
        else
        {
            memberRole = LineUpMemberRole.Create(
                command.LineUpMemberId, command.RoleId, now);
            creditStore.AddMemberRole(memberRole);
        }

        var person = await personStore.FindByIdAsync(
            member.PersonId, includeDeleted: true, cancellationToken);
        var memberRoles = await creditStore.ListMemberRolesAsync(
            [member.Id], cancellationToken);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(LineUpMemberRole), memberRole.Id,
            "add_role", beforeJson, CreditSnapshot.Serialize(memberRole),
            () => ToMemberResult(
                member, person,
                memberRoles.Append(memberRole)
                    .Where(role => !role.IsDeleted)
                    .Select(role => role.RoleId)
                    .Distinct()
                    .ToList()),
            cancellationToken);
    }

    public async Task<UseCaseResult<LineUpMemberResult>> HandleAsync(
        RemoveLineUpMemberRoleCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return Forbidden<LineUpMemberResult>();
        }

        var member = await creditStore.FindMemberByIdAsync(
            command.LineUpMemberId, includeDeleted: false, cancellationToken);
        if (member is null)
        {
            return UseCaseResult<LineUpMemberResult>.NotFound("Line-up member not found.");
        }

        var existing = await creditStore.FindMemberRoleAsync(
            command.LineUpMemberId, command.RoleId,
            includeDeleted: false, cancellationToken);
        if (existing is null)
        {
            return UseCaseResult<LineUpMemberResult>.NotFound(
                "Line-up member role not found.");
        }

        var beforeJson = CreditSnapshot.Serialize(existing);
        existing.SoftDelete(timeProvider.GetUtcNow());
        var person = await personStore.FindByIdAsync(
            member.PersonId, includeDeleted: true, cancellationToken);
        var memberRoles = await creditStore.ListMemberRolesAsync(
            [member.Id], cancellationToken);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(),
            nameof(LineUpMemberRole), existing.Id, "remove_role", beforeJson,
            CreditSnapshot.Serialize(existing),
            () => ToMemberResult(
                member, person,
                memberRoles.Where(role => !role.IsDeleted && role.Id != existing.Id)
                    .Select(role => role.RoleId)
                    .ToList()),
            cancellationToken);
    }

    public async Task<UseCaseResult<CreditResult>> HandleAsync(
        AddTitleCreditCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return Forbidden<CreditResult>();
        }

        var title = await titleStore.FindByIdAsync(
            command.TitleId, includeDeleted: false, cancellationToken);
        if (title is null)
        {
            return UseCaseResult<CreditResult>.NotFound("Title not found.");
        }

        var (person, role, error) = await ValidatePersonAndRoleAsync(
            command.PersonId, command.RoleId, RoleContextKind.TitleCredit,
            cancellationToken);
        if (error is not null)
        {
            return error;
        }

        TitleCredit credit;
        try
        {
            credit = TitleCredit.Create(
                command.TitleId, command.PersonId, command.RoleId,
                command.CreditedAs, command.CreditDetail, command.DisplayOrder,
                timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<CreditResult>.ValidationFailed(exception.Message);
        }

        var existing = await creditStore.ListTitleCreditsAsync(
            command.TitleId, cancellationToken);
        if (existing.Any(other =>
                other.PersonId == credit.PersonId && other.RoleId == credit.RoleId &&
                other.NormalizedCreditDetail == credit.NormalizedCreditDetail))
        {
            return DuplicateCredit();
        }

        creditStore.AddTitleCredit(credit);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(TitleCredit),
            credit.Id, "create", beforeJson: null, CreditSnapshot.Serialize(credit),
            () => ToCreditResult(credit, credit.TitleId, person, role),
            cancellationToken);
    }

    public async Task<UseCaseResult<CreditResult>> HandleAsync(
        AddSongCreditCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return Forbidden<CreditResult>();
        }

        var song = await songStore.FindByIdAsync(
            command.SongId, includeDeleted: false, cancellationToken);
        if (song is null)
        {
            return UseCaseResult<CreditResult>.NotFound("Song not found.");
        }

        var (person, role, error) = await ValidatePersonAndRoleAsync(
            command.PersonId, command.RoleId, RoleContextKind.SongCredit,
            cancellationToken);
        if (error is not null)
        {
            return error;
        }

        SongCredit credit;
        try
        {
            credit = SongCredit.Create(
                command.SongId, command.PersonId, command.RoleId,
                command.CreditedAs, command.CreditDetail, command.DisplayOrder,
                timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<CreditResult>.ValidationFailed(exception.Message);
        }

        var existing = await creditStore.ListSongCreditsAsync(
            command.SongId, cancellationToken);
        if (existing.Any(other =>
                other.PersonId == credit.PersonId && other.RoleId == credit.RoleId &&
                other.NormalizedCreditDetail == credit.NormalizedCreditDetail))
        {
            return DuplicateCredit();
        }

        creditStore.AddSongCredit(credit);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(SongCredit),
            credit.Id, "create", beforeJson: null, CreditSnapshot.Serialize(credit),
            () => ToCreditResult(credit, credit.SongId, person, role),
            cancellationToken);
    }

    public Task<UseCaseResult<CreditResult>> HandleAsync(
        UpdateTitleCreditCommand command, CancellationToken cancellationToken) =>
        ExecuteTitleCreditAsync(command.Actor, command.TitleCreditId, "update",
            (credit, now) => credit.UpdateDetails(
                command.CreditedAs, command.CreditDetail, command.DisplayOrder, now),
            cancellationToken);

    public Task<UseCaseResult<CreditResult>> HandleAsync(
        SoftDeleteTitleCreditCommand command, CancellationToken cancellationToken) =>
        ExecuteTitleCreditAsync(command.Actor, command.TitleCreditId, "soft_delete",
            (credit, now) => credit.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<CreditResult>> HandleAsync(
        RestoreTitleCreditCommand command, CancellationToken cancellationToken) =>
        ExecuteTitleCreditAsync(command.Actor, command.TitleCreditId, "restore",
            (credit, now) => credit.Restore(now), cancellationToken);

    public Task<UseCaseResult<CreditResult>> HandleAsync(
        UpdateSongCreditCommand command, CancellationToken cancellationToken) =>
        ExecuteSongCreditAsync(command.Actor, command.SongCreditId, "update",
            (credit, now) => credit.UpdateDetails(
                command.CreditedAs, command.CreditDetail, command.DisplayOrder, now),
            cancellationToken);

    public Task<UseCaseResult<CreditResult>> HandleAsync(
        SoftDeleteSongCreditCommand command, CancellationToken cancellationToken) =>
        ExecuteSongCreditAsync(command.Actor, command.SongCreditId, "soft_delete",
            (credit, now) => credit.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<CreditResult>> HandleAsync(
        RestoreSongCreditCommand command, CancellationToken cancellationToken) =>
        ExecuteSongCreditAsync(command.Actor, command.SongCreditId, "restore",
            (credit, now) => credit.Restore(now), cancellationToken);

    internal static LineUpMemberResult ToMemberResult(
        LineUpMember member, Person? person, IReadOnlyList<Guid> roleIds) => new(
        member.Id, member.LineUpId, member.PersonId, person?.BirthName ?? string.Empty,
        PartialDateResult.From(member.StartDate), PartialDateResult.From(member.EndDate),
        member.HasDefiniteChronologyWarning, roleIds, member.IsDeleted,
        member.CreatedAt, member.UpdatedAt,
        person?.Status.ToStorageValue());

    internal static CreditResult ToCreditResult(
        CreditBase credit, Guid targetId, Person? person, Role? role) => new(
        credit.Id, targetId, credit.PersonId, person?.BirthName ?? string.Empty,
        credit.RoleId, role?.CanonicalName ?? string.Empty,
        credit.CreditedAs, credit.CreditDetail, credit.DisplayOrder, credit.IsDeleted,
        credit.CreatedAt, credit.UpdatedAt,
        person?.Status.ToStorageValue());

    private static UseCaseResult<T> Forbidden<T>() =>
        UseCaseResult<T>.Forbidden("Only an Admin can change catalog records.");

    private static UseCaseResult<CreditResult> DuplicateCredit() =>
        UseCaseResult<CreditResult>.Conflict(
            "An identical credit already exists for this target, person, " +
            "role and detail.");

    private async Task<string?> ValidateRoleAsync(
        Guid roleId, RoleContextKind context, CancellationToken cancellationToken)
    {
        var role = await roleStore.FindByIdAsync(
            roleId, includeDeleted: false, cancellationToken);
        if (role is null)
        {
            return "Role not found.";
        }

        if (!role.IsActive)
        {
            return "The role is inactive and cannot be assigned.";
        }

        var contexts = await roleStore.ListContextsAsync(roleId, cancellationToken);
        return contexts.Any(roleContext =>
                roleContext.Context == context.ToStorageValue())
            ? null
            : $"The role '{role.CanonicalName}' is not applicable in the " +
              $"'{context.ToStorageValue()}' context.";
    }

    private async Task<(Person? Person, Role? Role, UseCaseResult<CreditResult>? Error)>
        ValidatePersonAndRoleAsync(
            Guid personId, Guid roleId, RoleContextKind context,
            CancellationToken cancellationToken)
    {
        var person = await personStore.FindByIdAsync(
            personId, includeDeleted: false, cancellationToken);
        if (person is null)
        {
            return (null, null,
                UseCaseResult<CreditResult>.NotFound("Person not found."));
        }

        var roleError = await ValidateRoleAsync(roleId, context, cancellationToken);
        if (roleError is not null)
        {
            return (person, null,
                roleError == "Role not found."
                    ? UseCaseResult<CreditResult>.NotFound(roleError)
                    : UseCaseResult<CreditResult>.ValidationFailed(roleError));
        }

        var role = await roleStore.FindByIdAsync(
            roleId, includeDeleted: false, cancellationToken);
        return (person, role, null);
    }

    private async Task<UseCaseResult<LineUpMemberResult>> ExecuteMemberAsync(
        ActorContext actor, Guid memberId, string operation,
        Action<LineUpMember, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(LineUpMember),
                memberId, operation, "Forbidden: Admin required.", cancellationToken);
            return Forbidden<LineUpMemberResult>();
        }

        var member = await creditStore.FindMemberByIdAsync(
            memberId, includeDeleted: true, cancellationToken);
        if (member is null)
        {
            return UseCaseResult<LineUpMemberResult>.NotFound("Line-up member not found.");
        }

        if (operation == "restore")
        {
            var members = await creditStore.ListMembersByLineUpAsync(
                member.LineUpId, cancellationToken);
            if (members.Any(other =>
                    other.Id != member.Id && other.PersonId == member.PersonId))
            {
                return UseCaseResult<LineUpMemberResult>.Conflict(
                    "The person is already a live member of this line-up.");
            }
        }

        var beforeJson = CreditSnapshot.Serialize(member);
        try
        {
            mutate(member, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<LineUpMemberResult>.ValidationFailed(exception.Message);
        }

        var person = await personStore.FindByIdAsync(
            member.PersonId, includeDeleted: true, cancellationToken);
        var memberRoles = await creditStore.ListMemberRolesAsync(
            [member.Id], cancellationToken);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(LineUpMember), member.Id,
            operation, beforeJson, CreditSnapshot.Serialize(member),
            () => ToMemberResult(
                member, person,
                memberRoles.Select(role => role.RoleId).ToList()),
            cancellationToken);
    }

    private async Task<UseCaseResult<CreditResult>> ExecuteTitleCreditAsync(
        ActorContext actor, Guid creditId, string operation,
        Action<TitleCredit, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(TitleCredit),
                creditId, operation, "Forbidden: Admin required.", cancellationToken);
            return Forbidden<CreditResult>();
        }

        var credit = await creditStore.FindTitleCreditByIdAsync(
            creditId, includeDeleted: true, cancellationToken);
        if (credit is null)
        {
            return UseCaseResult<CreditResult>.NotFound("Title credit not found.");
        }

        var beforeJson = CreditSnapshot.Serialize(credit);
        try
        {
            mutate(credit, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<CreditResult>.ValidationFailed(exception.Message);
        }

        if (operation is "update" or "restore")
        {
            var existing = await creditStore.ListTitleCreditsAsync(
                credit.TitleId, cancellationToken);
            if (existing.Any(other =>
                    other.Id != credit.Id && other.PersonId == credit.PersonId &&
                    other.RoleId == credit.RoleId &&
                    other.NormalizedCreditDetail == credit.NormalizedCreditDetail))
            {
                return DuplicateCredit();
            }
        }

        var person = await personStore.FindByIdAsync(
            credit.PersonId, includeDeleted: true, cancellationToken);
        var role = await roleStore.FindByIdAsync(
            credit.RoleId, includeDeleted: true, cancellationToken);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(TitleCredit), credit.Id,
            operation, beforeJson, CreditSnapshot.Serialize(credit),
            () => ToCreditResult(credit, credit.TitleId, person, role),
            cancellationToken);
    }

    private async Task<UseCaseResult<CreditResult>> ExecuteSongCreditAsync(
        ActorContext actor, Guid creditId, string operation,
        Action<SongCredit, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(SongCredit),
                creditId, operation, "Forbidden: Admin required.", cancellationToken);
            return Forbidden<CreditResult>();
        }

        var credit = await creditStore.FindSongCreditByIdAsync(
            creditId, includeDeleted: true, cancellationToken);
        if (credit is null)
        {
            return UseCaseResult<CreditResult>.NotFound("Song credit not found.");
        }

        var beforeJson = CreditSnapshot.Serialize(credit);
        try
        {
            mutate(credit, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<CreditResult>.ValidationFailed(exception.Message);
        }

        if (operation is "update" or "restore")
        {
            var existing = await creditStore.ListSongCreditsAsync(
                credit.SongId, cancellationToken);
            if (existing.Any(other =>
                    other.Id != credit.Id && other.PersonId == credit.PersonId &&
                    other.RoleId == credit.RoleId &&
                    other.NormalizedCreditDetail == credit.NormalizedCreditDetail))
            {
                return DuplicateCredit();
            }
        }

        var person = await personStore.FindByIdAsync(
            credit.PersonId, includeDeleted: true, cancellationToken);
        var role = await roleStore.FindByIdAsync(
            credit.RoleId, includeDeleted: true, cancellationToken);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(SongCredit), credit.Id,
            operation, beforeJson, CreditSnapshot.Serialize(credit),
            () => ToCreditResult(credit, credit.SongId, person, role),
            cancellationToken);
    }

}

/// <summary>
/// Membership/credit reads. The public only sees them when the target
/// record is Published, and only for Published Persons (P2-14/P2-18).
/// </summary>
public sealed class CreditQueryHandlers(
    ICreditStore creditStore,
    ILineUpStore lineUpStore,
    IPersonStore personStore,
    IRoleStore roleStore,
    ITitleStore titleStore,
    ISongStore songStore)
{
    public async Task<UseCaseResult<IReadOnlyList<LineUpMemberResult>>> HandleAsync(
        ListLineUpMembersQuery query, CancellationToken cancellationToken)
    {
        var isAdmin = query.Actor?.IsAdmin == true;
        var lineUp = await lineUpStore.FindByIdAsync(
            query.LineUpId, includeDeleted: false, cancellationToken);
        if (lineUp is null || (!isAdmin && lineUp.Status != CatalogStatus.Published))
        {
            return UseCaseResult<IReadOnlyList<LineUpMemberResult>>.NotFound(
                "Line-up not found.");
        }

        var members = await creditStore.ListMembersByLineUpAsync(
            query.LineUpId, cancellationToken);
        var persons = await personStore.ListByIdsAsync(
            members.Select(member => member.PersonId).Distinct().ToList(),
            cancellationToken);
        var personsById = persons.ToDictionary(person => person.Id);
        var memberRoles = await creditStore.ListMemberRolesAsync(
            members.Select(member => member.Id).ToList(), cancellationToken);
        var rolesByMember = memberRoles
            .GroupBy(role => role.LineUpMemberId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(role => role.RoleId).ToList());
        var items = members
            .Where(member => isAdmin ||
                (personsById.TryGetValue(member.PersonId, out var person) &&
                 person.Status == CatalogStatus.Published && !person.IsDeleted))
            .Select(member => CreditCommandHandlers.ToMemberResult(
                member,
                personsById.GetValueOrDefault(member.PersonId),
                rolesByMember.GetValueOrDefault(member.Id) ?? new List<Guid>()))
            .ToList();
        return UseCaseResult<IReadOnlyList<LineUpMemberResult>>.Success(items);
    }

    public async Task<UseCaseResult<IReadOnlyList<CreditResult>>> HandleAsync(
        ListTitleCreditsQuery query, CancellationToken cancellationToken)
    {
        var isAdmin = query.Actor?.IsAdmin == true;
        var title = await titleStore.FindByIdAsync(
            query.TitleId, includeDeleted: false, cancellationToken);
        if (title is null || (!isAdmin && title.Status != CatalogStatus.Published))
        {
            return UseCaseResult<IReadOnlyList<CreditResult>>.NotFound(
                "Title not found.");
        }

        var credits = await creditStore.ListTitleCreditsAsync(
            query.TitleId, cancellationToken);
        return UseCaseResult<IReadOnlyList<CreditResult>>.Success(
            await ToResultsAsync(credits, credit => credit.TitleId, isAdmin,
                cancellationToken));
    }

    public async Task<UseCaseResult<IReadOnlyList<CreditResult>>> HandleAsync(
        ListSongCreditsQuery query, CancellationToken cancellationToken)
    {
        var isAdmin = query.Actor?.IsAdmin == true;
        var song = await songStore.FindByIdAsync(
            query.SongId, includeDeleted: false, cancellationToken);
        if (song is null || (!isAdmin && song.Status != CatalogStatus.Published))
        {
            return UseCaseResult<IReadOnlyList<CreditResult>>.NotFound(
                "Song not found.");
        }

        var credits = await creditStore.ListSongCreditsAsync(
            query.SongId, cancellationToken);
        return UseCaseResult<IReadOnlyList<CreditResult>>.Success(
            await ToResultsAsync(credits, credit => credit.SongId, isAdmin,
                cancellationToken));
    }

    private async Task<IReadOnlyList<CreditResult>> ToResultsAsync<TCredit>(
        IReadOnlyList<TCredit> credits,
        Func<TCredit, Guid> targetId,
        bool isAdmin,
        CancellationToken cancellationToken)
        where TCredit : CreditBase
    {
        var persons = await personStore.ListByIdsAsync(
            credits.Select(credit => credit.PersonId).Distinct().ToList(),
            cancellationToken);
        var personsById = persons.ToDictionary(person => person.Id);
        var roles = await roleStore.ListAsync(
            includeInactive: true, cancellationToken);
        var rolesById = roles.ToDictionary(role => role.Id);
        return credits
            .Where(credit => isAdmin ||
                (personsById.TryGetValue(credit.PersonId, out var person) &&
                 person.Status == CatalogStatus.Published && !person.IsDeleted))
            .OrderBy(credit => credit.DisplayOrder ?? int.MaxValue)
            .ThenBy(credit => credit.CreatedAt)
            .Select(credit => CreditCommandHandlers.ToCreditResult(
                credit, targetId(credit),
                personsById.GetValueOrDefault(credit.PersonId),
                rolesById.GetValueOrDefault(credit.RoleId)))
            .ToList();
    }
}
