using System.Text.Json;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.Roles;

public sealed record RoleResult(
    Guid Id, string CanonicalName, string Slug, string Category,
    string? Description, int DisplayOrder, bool IsActive, bool IsDeleted,
    IReadOnlyList<string> Contexts,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static RoleResult From(Role role, IReadOnlyList<RoleContext> contexts) => new(
        role.Id, role.CanonicalName, role.Slug, role.Category, role.Description,
        role.DisplayOrder, role.IsActive, role.IsDeleted,
        contexts.Where(context => !context.IsDeleted)
            .Select(context => context.Context)
            .OrderBy(context => context, StringComparer.Ordinal)
            .ToList(),
        role.CreatedAt, role.UpdatedAt);
}

public sealed record RoleAliasResult(
    Guid Id, Guid RoleId, string Alias, string? Note,
    bool IsAmbiguous, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record CreateRoleCommand(
    ActorContext Actor, string CanonicalName, string Category,
    string? Description, int DisplayOrder);
public sealed record RenameRoleCommand(ActorContext Actor, Guid RoleId, string CanonicalName);
public sealed record UpdateRoleDetailsCommand(
    ActorContext Actor, Guid RoleId, string Category, string? Description, int DisplayOrder);
public sealed record ActivateRoleCommand(ActorContext Actor, Guid RoleId);
public sealed record DeactivateRoleCommand(ActorContext Actor, Guid RoleId);
public sealed record SoftDeleteRoleCommand(ActorContext Actor, Guid RoleId);
public sealed record RestoreRoleCommand(ActorContext Actor, Guid RoleId);
public sealed record AddRoleContextCommand(ActorContext Actor, Guid RoleId, string Context);
public sealed record RemoveRoleContextCommand(
    ActorContext Actor, Guid RoleId, string Context);
public sealed record AddRoleAliasCommand(
    ActorContext Actor, Guid RoleId, string Alias, string? Note,
    bool OverrideCanonicalCollision = false);
public sealed record SoftDeleteRoleAliasCommand(ActorContext Actor, Guid RoleAliasId);
public sealed record RestoreRoleAliasCommand(ActorContext Actor, Guid RoleAliasId);
public sealed record ListRolesQuery(
    ActorContext? Actor, string? Context = null, bool IncludeDeleted = false);
public sealed record GetRoleQuery(ActorContext? Actor, Guid RoleId);
public sealed record ListRoleAliasesQuery(
    ActorContext? Actor, Guid RoleId, bool IncludeDeleted = false);

public interface IRoleStore
{
    Task<Role?> FindByIdAsync(
        Guid roleId, bool includeDeleted, CancellationToken cancellationToken);
    void Add(Role role);
    Task<IReadOnlyList<Role>> ListAsync(
        bool includeInactive, CancellationToken cancellationToken, bool includeDeleted = false);
    Task<Role?> FindLiveByNormalizedNameAsync(
        string normalizedName, CancellationToken cancellationToken);
    Task<Role?> FindLiveBySlugAsync(string slug, CancellationToken cancellationToken);
    Task<IReadOnlyList<RoleContext>> ListContextsAsync(
        Guid roleId, CancellationToken cancellationToken);
    Task<IReadOnlyList<RoleContext>> ListAllContextsAsync(
        CancellationToken cancellationToken);
    Task<RoleContext?> FindContextAsync(
        Guid roleId, string context, bool includeDeleted,
        CancellationToken cancellationToken);
    void AddContext(RoleContext roleContext);
    Task<RoleAlias?> FindAliasByIdAsync(
        Guid roleAliasId, bool includeDeleted, CancellationToken cancellationToken);
    void AddAlias(RoleAlias alias);
    Task<IReadOnlyList<RoleAlias>> ListAliasesAsync(
        Guid roleId, CancellationToken cancellationToken, bool includeDeleted = false);

    /// <summary>Live aliases with this normalized form on other Roles (Q7 ambiguity).</summary>
    Task<int> CountLiveAliasesWithNormalizedAsync(
        string normalizedAlias, Guid excludeRoleId, CancellationToken cancellationToken);
    Task<IReadOnlySet<string>> ListAmbiguousAliasNamesAsync(
        IReadOnlyCollection<string> normalizedAliases, Guid excludeRoleId,
        CancellationToken cancellationToken);
}

internal static class RoleSnapshot
{
    public static string Serialize(Role role) => JsonSerializer.Serialize(new
    {
        id = role.Id, canonicalName = role.CanonicalName, slug = role.Slug,
        category = role.Category, description = role.Description,
        displayOrder = role.DisplayOrder, isActive = role.IsActive,
        isDeleted = role.IsDeleted,
        createdAt = role.CreatedAt, updatedAt = role.UpdatedAt,
    });

    public static string Serialize(RoleContext context) => JsonSerializer.Serialize(new
    {
        id = context.Id, roleId = context.RoleId, context = context.Context,
        isDeleted = context.IsDeleted,
        createdAt = context.CreatedAt, updatedAt = context.UpdatedAt,
    });

    public static string Serialize(RoleAlias alias) => JsonSerializer.Serialize(new
    {
        id = alias.Id, roleId = alias.RoleId, alias = alias.Alias, note = alias.Note,
        isDeleted = alias.IsDeleted,
        createdAt = alias.CreatedAt, updatedAt = alias.UpdatedAt,
    });
}

/// <summary>
/// Role administration (step 3.1) and Q7 alias rules: normalized alias
/// unique per Role, cross-Role collisions allowed but flagged ambiguous,
/// and an alias equal to another Role's canonical name blocked unless an
/// Admin explicitly overrides with a note.
/// </summary>
public sealed class RoleCommandHandlers(
    IRoleStore roleStore, ICatalogUnitOfWork unitOfWork, TimeProvider timeProvider)
{
    public async Task<UseCaseResult<RoleResult>> HandleAsync(
        CreateRoleCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<RoleResult>.Forbidden(
                "Only an Admin can administer catalog roles.");
        }

        Role role;
        try
        {
            role = Role.Create(
                command.CanonicalName,
                RoleCategoryExtensions.ParseCategory(command.Category),
                command.Description, command.DisplayOrder, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<RoleResult>.ValidationFailed(exception.Message);
        }

        var nameConflict = await roleStore.FindLiveByNormalizedNameAsync(
            role.NormalizedCanonicalName, cancellationToken);
        var slugConflict = await roleStore.FindLiveBySlugAsync(
            role.Slug, cancellationToken);
        if (nameConflict is not null || slugConflict is not null)
        {
            return UseCaseResult<RoleResult>.Conflict(
                "A live role with the same normalized name or slug already exists.");
        }

        roleStore.Add(role);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(Role), role.Id,
            "create", beforeJson: null, RoleSnapshot.Serialize(role),
            () => RoleResult.From(role, []), cancellationToken);
    }

    public Task<UseCaseResult<RoleResult>> HandleAsync(
        RenameRoleCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.RoleId, "rename",
            (role, now) => role.Rename(command.CanonicalName, now), cancellationToken);

    public Task<UseCaseResult<RoleResult>> HandleAsync(
        UpdateRoleDetailsCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.RoleId, "update_details",
            (role, now) => role.UpdateDetails(
                RoleCategoryExtensions.ParseCategory(command.Category),
                command.Description, command.DisplayOrder, now),
            cancellationToken);

    public Task<UseCaseResult<RoleResult>> HandleAsync(
        ActivateRoleCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.RoleId, "activate",
            (role, now) => role.Activate(now), cancellationToken);

    public Task<UseCaseResult<RoleResult>> HandleAsync(
        DeactivateRoleCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.RoleId, "deactivate",
            (role, now) => role.Deactivate(now), cancellationToken);

    public Task<UseCaseResult<RoleResult>> HandleAsync(
        SoftDeleteRoleCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.RoleId, "soft_delete",
            (role, now) => role.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<RoleResult>> HandleAsync(
        RestoreRoleCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.RoleId, "restore",
            (role, now) => role.Restore(now), cancellationToken);

    public async Task<UseCaseResult<RoleResult>> HandleAsync(
        AddRoleContextCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<RoleResult>.Forbidden(
                "Only an Admin can administer catalog roles.");
        }

        RoleContextKind context;
        try
        {
            context = RoleContextKindExtensions.ParseContext(command.Context);
        }
        catch (DomainException exception)
        {
            return UseCaseResult<RoleResult>.ValidationFailed(exception.Message);
        }

        var role = await roleStore.FindByIdAsync(
            command.RoleId, includeDeleted: false, cancellationToken);
        if (role is null)
        {
            return UseCaseResult<RoleResult>.NotFound("Role not found.");
        }

        var existing = await roleStore.FindContextAsync(
            command.RoleId, context.ToStorageValue(),
            includeDeleted: true, cancellationToken);
        var now = timeProvider.GetUtcNow();
        RoleContext roleContext;
        string? beforeJson = null;
        if (existing is not null && !existing.IsDeleted)
        {
            return UseCaseResult<RoleResult>.Conflict(
                "The role is already applicable in this context.");
        }

        if (existing is not null)
        {
            beforeJson = RoleSnapshot.Serialize(existing);
            existing.Restore(now);
            roleContext = existing;
        }
        else
        {
            roleContext = RoleContext.Create(command.RoleId, context, now);
            roleStore.AddContext(roleContext);
        }

        var contexts = await roleStore.ListContextsAsync(command.RoleId, cancellationToken);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(RoleContext), roleContext.Id,
            "add_context", beforeJson, RoleSnapshot.Serialize(roleContext),
            () => RoleResult.From(role, contexts.Append(roleContext).ToList()),
            cancellationToken);
    }

    public async Task<UseCaseResult<RoleResult>> HandleAsync(
        RemoveRoleContextCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<RoleResult>.Forbidden(
                "Only an Admin can administer catalog roles.");
        }

        RoleContextKind context;
        try
        {
            context = RoleContextKindExtensions.ParseContext(command.Context);
        }
        catch (DomainException exception)
        {
            return UseCaseResult<RoleResult>.ValidationFailed(exception.Message);
        }

        var role = await roleStore.FindByIdAsync(
            command.RoleId, includeDeleted: false, cancellationToken);
        if (role is null)
        {
            return UseCaseResult<RoleResult>.NotFound("Role not found.");
        }

        var existing = await roleStore.FindContextAsync(
            command.RoleId, context.ToStorageValue(),
            includeDeleted: false, cancellationToken);
        if (existing is null)
        {
            return UseCaseResult<RoleResult>.NotFound("Role context not found.");
        }

        var beforeJson = RoleSnapshot.Serialize(existing);
        existing.SoftDelete(timeProvider.GetUtcNow());
        var contexts = await roleStore.ListContextsAsync(command.RoleId, cancellationToken);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(RoleContext),
            existing.Id, "remove_context", beforeJson, RoleSnapshot.Serialize(existing),
            () => RoleResult.From(role, contexts), cancellationToken);
    }

    public async Task<UseCaseResult<RoleAliasResult>> HandleAsync(
        AddRoleAliasCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<RoleAliasResult>.Forbidden(
                "Only an Admin can administer catalog roles.");
        }

        var role = await roleStore.FindByIdAsync(
            command.RoleId, includeDeleted: false, cancellationToken);
        if (role is null)
        {
            return UseCaseResult<RoleAliasResult>.NotFound("Role not found.");
        }

        RoleAlias alias;
        try
        {
            alias = RoleAlias.Create(
                command.RoleId, command.Alias, command.Note, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<RoleAliasResult>.ValidationFailed(exception.Message);
        }

        var existingAliases = await roleStore.ListAliasesAsync(
            command.RoleId, cancellationToken);
        if (existingAliases.Any(existing =>
                existing.NormalizedAlias == alias.NormalizedAlias))
        {
            return UseCaseResult<RoleAliasResult>.Conflict(
                "This alias is already registered for the role.");
        }

        // Q7: alias equal to another Role's canonical name is blocked
        // unless an Admin explicitly overrides with a note.
        var canonicalCollision = await roleStore.FindLiveByNormalizedNameAsync(
            alias.NormalizedAlias, cancellationToken);
        if (canonicalCollision is not null && canonicalCollision.Id != command.RoleId)
        {
            if (!command.OverrideCanonicalCollision ||
                string.IsNullOrWhiteSpace(command.Note))
            {
                return UseCaseResult<RoleAliasResult>.Conflict(
                    "The alias matches another role's canonical name; " +
                    "an explicit Admin override with a note is required.");
            }
        }

        var ambiguousCount = await roleStore.CountLiveAliasesWithNormalizedAsync(
            alias.NormalizedAlias, command.RoleId, cancellationToken);
        roleStore.AddAlias(alias);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(RoleAlias),
            alias.Id, "create", beforeJson: null, RoleSnapshot.Serialize(alias),
            () => ToResult(alias, ambiguousCount > 0), cancellationToken);
    }

    public Task<UseCaseResult<RoleAliasResult>> HandleAsync(
        SoftDeleteRoleAliasCommand command, CancellationToken cancellationToken) =>
        ExecuteAliasAsync(command.Actor, command.RoleAliasId, "soft_delete",
            (alias, now) => alias.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<RoleAliasResult>> HandleAsync(
        RestoreRoleAliasCommand command, CancellationToken cancellationToken) =>
        ExecuteAliasAsync(command.Actor, command.RoleAliasId, "restore",
            (alias, now) => alias.Restore(now), cancellationToken);

    internal static RoleAliasResult ToResult(RoleAlias alias, bool isAmbiguous) => new(
        alias.Id, alias.RoleId, alias.Alias, alias.Note, isAmbiguous, alias.IsDeleted,
        alias.CreatedAt, alias.UpdatedAt);

    private async Task<UseCaseResult<RoleAliasResult>> ExecuteAliasAsync(
        ActorContext actor, Guid roleAliasId, string operation,
        Action<RoleAlias, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(RoleAlias),
                roleAliasId, operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<RoleAliasResult>.Forbidden(
                "Only an Admin can administer catalog roles.");
        }

        var alias = await roleStore.FindAliasByIdAsync(
            roleAliasId, includeDeleted: true, cancellationToken);
        if (alias is null)
        {
            return UseCaseResult<RoleAliasResult>.NotFound("Role alias not found.");
        }

        if (operation == "restore")
        {
            if (await roleStore.FindByIdAsync(
                    alias.RoleId, includeDeleted: false, cancellationToken) is null)
            {
                return UseCaseResult<RoleAliasResult>.Conflict(
                    "Restore the parent role before restoring this alias.");
            }

            var existingAliases = await roleStore.ListAliasesAsync(
                alias.RoleId, cancellationToken);
            var canonicalConflict = await roleStore.FindLiveByNormalizedNameAsync(
                alias.NormalizedAlias, cancellationToken);
            if (existingAliases.Any(item => item.Id != alias.Id &&
                    item.NormalizedAlias == alias.NormalizedAlias) ||
                (canonicalConflict is not null && canonicalConflict.Id != alias.RoleId))
            {
                return UseCaseResult<RoleAliasResult>.Conflict(
                    "A live alias or canonical role name already uses this normalized value.");
            }
        }

        var beforeJson = RoleSnapshot.Serialize(alias);
        try
        {
            mutate(alias, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<RoleAliasResult>.ValidationFailed(exception.Message);
        }

        var ambiguousCount = await roleStore.CountLiveAliasesWithNormalizedAsync(
            alias.NormalizedAlias, alias.RoleId, cancellationToken);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(RoleAlias), alias.Id,
            operation, beforeJson, RoleSnapshot.Serialize(alias),
            () => ToResult(alias, ambiguousCount > 0), cancellationToken);
    }

    private async Task<UseCaseResult<RoleResult>> ExecuteAsync(
        ActorContext actor, Guid roleId, string operation,
        Action<Role, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Role), roleId,
                operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<RoleResult>.Forbidden(
                "Only an Admin can administer catalog roles.");
        }

        var role = await roleStore.FindByIdAsync(
            roleId, includeDeleted: true, cancellationToken);
        if (role is null)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Role), roleId,
                operation, "Role not found.", cancellationToken);
            return UseCaseResult<RoleResult>.NotFound("Role not found.");
        }

        if (operation == "restore")
        {
            var nameConflict = await roleStore.FindLiveByNormalizedNameAsync(
                role.NormalizedCanonicalName, cancellationToken);
            var slugConflict = await roleStore.FindLiveBySlugAsync(
                role.Slug, cancellationToken);
            if ((nameConflict is not null && nameConflict.Id != role.Id) ||
                (slugConflict is not null && slugConflict.Id != role.Id))
            {
                return UseCaseResult<RoleResult>.Conflict(
                    "A live role with the same canonical name or slug already exists.");
            }
        }

        var beforeJson = RoleSnapshot.Serialize(role);
        try
        {
            mutate(role, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Role), roleId,
                operation, exception.Message, cancellationToken);
            return UseCaseResult<RoleResult>.ValidationFailed(exception.Message);
        }

        var contexts = await roleStore.ListContextsAsync(roleId, cancellationToken);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Role), role.Id,
            operation, beforeJson, RoleSnapshot.Serialize(role),
            () => RoleResult.From(role, contexts), cancellationToken);
    }
}

public sealed class RoleQueryHandlers(IRoleStore roleStore)
{
    /// <summary>Public listing shows active Roles only; Admin also sees inactive.</summary>
    public async Task<UseCaseResult<IReadOnlyList<RoleResult>>> HandleAsync(
        ListRolesQuery query, CancellationToken cancellationToken)
    {
        string? contextFilter = null;
        if (!string.IsNullOrWhiteSpace(query.Context))
        {
            try
            {
                contextFilter =
                    RoleContextKindExtensions.ParseContext(query.Context).ToStorageValue();
            }
            catch (DomainException exception)
            {
                return UseCaseResult<IReadOnlyList<RoleResult>>.ValidationFailed(
                    exception.Message);
            }
        }

        var roles = await roleStore.ListAsync(
            includeInactive: query.Actor?.IsAdmin == true, cancellationToken,
            includeDeleted: query.Actor?.IsAdmin == true && query.IncludeDeleted);
        var allContexts = await roleStore.ListAllContextsAsync(cancellationToken);
        var contextsByRole = allContexts
            .GroupBy(context => context.RoleId)
            .ToDictionary(group => group.Key, group => group.ToList());
        var items = roles
            .Where(role => contextFilter is null ||
                (contextsByRole.TryGetValue(role.Id, out var contexts) &&
                 contexts.Any(context => context.Context == contextFilter)))
            .Select(role => RoleResult.From(
                role,
                contextsByRole.TryGetValue(role.Id, out var roleContexts)
                    ? roleContexts
                    : Array.Empty<RoleContext>()))
            .ToList();
        return UseCaseResult<IReadOnlyList<RoleResult>>.Success(items);
    }

    public async Task<UseCaseResult<RoleResult>> HandleAsync(
        GetRoleQuery query, CancellationToken cancellationToken)
    {
        var role = await roleStore.FindByIdAsync(
            query.RoleId, includeDeleted: false, cancellationToken);
        if (role is null || (query.Actor?.IsAdmin != true && !role.IsActive))
        {
            return UseCaseResult<RoleResult>.NotFound("Role not found.");
        }

        var contexts = await roleStore.ListContextsAsync(query.RoleId, cancellationToken);
        return UseCaseResult<RoleResult>.Success(RoleResult.From(role, contexts));
    }

    public async Task<UseCaseResult<IReadOnlyList<RoleAliasResult>>> HandleAsync(
        ListRoleAliasesQuery query, CancellationToken cancellationToken)
    {
        var role = await roleStore.FindByIdAsync(
            query.RoleId,
            includeDeleted: query.Actor?.IsAdmin == true && query.IncludeDeleted,
            cancellationToken);
        if (role is null || (query.Actor?.IsAdmin != true && !role.IsActive))
        {
            return UseCaseResult<IReadOnlyList<RoleAliasResult>>.NotFound(
                "Role not found.");
        }

        var aliases = await roleStore.ListAliasesAsync(
            query.RoleId, cancellationToken,
            includeDeleted: query.Actor?.IsAdmin == true && query.IncludeDeleted);
        var ambiguousNames = aliases.Count == 0
            ? new HashSet<string>(StringComparer.Ordinal)
            : await roleStore.ListAmbiguousAliasNamesAsync(
                aliases.Select(alias => alias.NormalizedAlias).Distinct().ToArray(),
                query.RoleId, cancellationToken);
        var results = aliases
            .Select(alias => RoleCommandHandlers.ToResult(
                alias, ambiguousNames.Contains(alias.NormalizedAlias)))
            .ToList();

        return UseCaseResult<IReadOnlyList<RoleAliasResult>>.Success(results);
    }
}
