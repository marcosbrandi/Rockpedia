using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Credits;
using Rockpedia.Application.Persons;
using Rockpedia.Application.Roles;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

public sealed class PersonStore(CatalogDbContext dbContext) : IPersonStore
{
    public Task<Person?> FindByIdAsync(
        Guid personId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.Persons.FirstOrDefaultAsync(
            person => person.Id == personId && (includeDeleted || !person.IsDeleted),
            cancellationToken);

    public void Add(Person person) => dbContext.Persons.Add(person);

    public async Task<(IReadOnlyList<Person> Items, int TotalCount)> SearchAsync(
        string? searchTerm, bool includeUnpublished, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Persons.AsNoTracking()
            .Where(person => !person.IsDeleted);
        if (!includeUnpublished)
        {
            query = query.Where(person => person.Status == CatalogStatus.Published);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(person => person.BirthName.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(person => person.BirthName)
            .ThenBy(person => person.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    public Task<Person?> FindLiveByArtistIdAsync(
        Guid artistId, CancellationToken cancellationToken) =>
        dbContext.Persons.FirstOrDefaultAsync(
            person => person.ArtistId == artistId && !person.IsDeleted,
            cancellationToken);

    public async Task<IReadOnlyList<Person>> ListByIdsAsync(
        IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken) =>
        await dbContext.Persons.AsNoTracking()
            .Where(person => personIds.Contains(person.Id))
            .ToListAsync(cancellationToken);
}

public sealed class RoleStore(CatalogDbContext dbContext) : IRoleStore
{
    public Task<Role?> FindByIdAsync(
        Guid roleId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.Roles.FirstOrDefaultAsync(
            role => role.Id == roleId && (includeDeleted || !role.IsDeleted),
            cancellationToken);

    public void Add(Role role) => dbContext.Roles.Add(role);

    public async Task<IReadOnlyList<Role>> ListAsync(
        bool includeInactive, CancellationToken cancellationToken, bool includeDeleted = false)
    {
        var query = dbContext.Roles.AsNoTracking();
        if (!includeDeleted) query = query.Where(role => !role.IsDeleted);
        if (!includeInactive)
        {
            query = query.Where(role => role.IsActive);
        }

        return await query
            .OrderBy(role => role.DisplayOrder)
            .ThenBy(role => role.CanonicalName)
            .ThenBy(role => role.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Role?> FindLiveByNormalizedNameAsync(
        string normalizedName, CancellationToken cancellationToken) =>
        dbContext.Roles.AsNoTracking().FirstOrDefaultAsync(
            role => role.NormalizedCanonicalName == normalizedName && !role.IsDeleted,
            cancellationToken);

    public Task<Role?> FindLiveBySlugAsync(
        string slug, CancellationToken cancellationToken) =>
        dbContext.Roles.AsNoTracking().FirstOrDefaultAsync(
            role => role.Slug == slug && !role.IsDeleted,
            cancellationToken);

    public async Task<IReadOnlyList<RoleContext>> ListContextsAsync(
        Guid roleId, CancellationToken cancellationToken) =>
        await dbContext.RoleContexts.AsNoTracking()
            .Where(context => context.RoleId == roleId && !context.IsDeleted)
            .OrderBy(context => context.Context)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RoleContext>> ListAllContextsAsync(
        CancellationToken cancellationToken) =>
        await dbContext.RoleContexts.AsNoTracking()
            .Where(context => !context.IsDeleted)
            .ToListAsync(cancellationToken);

    public Task<RoleContext?> FindContextAsync(
        Guid roleId, string context, bool includeDeleted,
        CancellationToken cancellationToken) =>
        dbContext.RoleContexts.FirstOrDefaultAsync(
            roleContext => roleContext.RoleId == roleId &&
                           roleContext.Context == context &&
                           (includeDeleted || !roleContext.IsDeleted),
            cancellationToken);

    public void AddContext(RoleContext roleContext) =>
        dbContext.RoleContexts.Add(roleContext);

    public Task<RoleAlias?> FindAliasByIdAsync(
        Guid roleAliasId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.RoleAliases.FirstOrDefaultAsync(
            alias => alias.Id == roleAliasId && (includeDeleted || !alias.IsDeleted),
            cancellationToken);

    public void AddAlias(RoleAlias alias) => dbContext.RoleAliases.Add(alias);

    public async Task<IReadOnlyList<RoleAlias>> ListAliasesAsync(
        Guid roleId, CancellationToken cancellationToken, bool includeDeleted = false) =>
        await dbContext.RoleAliases.AsNoTracking()
            .Where(alias => alias.RoleId == roleId && (includeDeleted || !alias.IsDeleted))
            .OrderBy(alias => alias.Alias)
            .ThenBy(alias => alias.Id)
            .ToListAsync(cancellationToken);

    public Task<int> CountLiveAliasesWithNormalizedAsync(
        string normalizedAlias, Guid excludeRoleId,
        CancellationToken cancellationToken) =>
        dbContext.RoleAliases.CountAsync(
            alias => alias.NormalizedAlias == normalizedAlias &&
                     alias.RoleId != excludeRoleId && !alias.IsDeleted,
            cancellationToken);

    public async Task<IReadOnlySet<string>> ListAmbiguousAliasNamesAsync(
        IReadOnlyCollection<string> normalizedAliases, Guid excludeRoleId,
        CancellationToken cancellationToken) =>
        (await dbContext.RoleAliases.AsNoTracking()
            .Where(alias => normalizedAliases.Contains(alias.NormalizedAlias) &&
                            alias.RoleId != excludeRoleId && !alias.IsDeleted)
            .Select(alias => alias.NormalizedAlias)
            .Distinct()
            .ToListAsync(cancellationToken))
        .ToHashSet(StringComparer.Ordinal);
}

public sealed class CreditStore(CatalogDbContext dbContext) : ICreditStore
{
    public Task<LineUpMember?> FindMemberByIdAsync(
        Guid memberId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.LineUpMembers.FirstOrDefaultAsync(
            member => member.Id == memberId && (includeDeleted || !member.IsDeleted),
            cancellationToken);

    public void AddMember(LineUpMember member) => dbContext.LineUpMembers.Add(member);

    public async Task<IReadOnlyList<LineUpMember>> ListMembersByLineUpAsync(
        Guid lineUpId, CancellationToken cancellationToken) =>
        await dbContext.LineUpMembers.AsNoTracking()
            .Where(member => member.LineUpId == lineUpId && !member.IsDeleted)
            .OrderBy(member => member.CreatedAt)
            .ThenBy(member => member.Id)
            .ToListAsync(cancellationToken);

    public Task<LineUpMemberRole?> FindMemberRoleAsync(
        Guid memberId, Guid roleId, bool includeDeleted,
        CancellationToken cancellationToken) =>
        dbContext.LineUpMemberRoles.FirstOrDefaultAsync(
            memberRole => memberRole.LineUpMemberId == memberId &&
                          memberRole.RoleId == roleId &&
                          (includeDeleted || !memberRole.IsDeleted),
            cancellationToken);

    public void AddMemberRole(LineUpMemberRole memberRole) =>
        dbContext.LineUpMemberRoles.Add(memberRole);

    public async Task<IReadOnlyList<LineUpMemberRole>> ListMemberRolesAsync(
        IReadOnlyCollection<Guid> memberIds, CancellationToken cancellationToken) =>
        await dbContext.LineUpMemberRoles.AsNoTracking()
            .Where(memberRole => memberIds.Contains(memberRole.LineUpMemberId) &&
                                 !memberRole.IsDeleted)
            .ToListAsync(cancellationToken);

    public Task<TitleCredit?> FindTitleCreditByIdAsync(
        Guid creditId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.TitleCredits.FirstOrDefaultAsync(
            credit => credit.Id == creditId && (includeDeleted || !credit.IsDeleted),
            cancellationToken);

    public void AddTitleCredit(TitleCredit credit) =>
        dbContext.TitleCredits.Add(credit);

    public async Task<IReadOnlyList<TitleCredit>> ListTitleCreditsAsync(
        Guid titleId, CancellationToken cancellationToken) =>
        await dbContext.TitleCredits.AsNoTracking()
            .Where(credit => credit.TitleId == titleId && !credit.IsDeleted)
            .OrderBy(credit => credit.DisplayOrder ?? int.MaxValue)
            .ThenBy(credit => credit.CreatedAt)
            .ThenBy(credit => credit.Id)
            .ToListAsync(cancellationToken);

    public Task<SongCredit?> FindSongCreditByIdAsync(
        Guid creditId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.SongCredits.FirstOrDefaultAsync(
            credit => credit.Id == creditId && (includeDeleted || !credit.IsDeleted),
            cancellationToken);

    public void AddSongCredit(SongCredit credit) => dbContext.SongCredits.Add(credit);

    public async Task<IReadOnlyList<SongCredit>> ListSongCreditsAsync(
        Guid songId, CancellationToken cancellationToken) =>
        await dbContext.SongCredits.AsNoTracking()
            .Where(credit => credit.SongId == songId && !credit.IsDeleted)
            .OrderBy(credit => credit.DisplayOrder ?? int.MaxValue)
            .ThenBy(credit => credit.CreatedAt)
            .ThenBy(credit => credit.Id)
            .ToListAsync(cancellationToken);
}

public sealed class PersonActivityStore(CatalogDbContext dbContext)
    : IPersonActivityStore
{
    public Task<PersonActivityType?> FindTypeByIdAsync(
        Guid activityTypeId, bool includeDeleted,
        CancellationToken cancellationToken) =>
        dbContext.PersonActivityTypes.FirstOrDefaultAsync(
            type => type.Id == activityTypeId &&
                    (includeDeleted || !type.IsDeleted),
            cancellationToken);

    public void AddType(PersonActivityType type) =>
        dbContext.PersonActivityTypes.Add(type);

    public async Task<IReadOnlyList<PersonActivityType>> ListTypesAsync(
        bool includeInactive, CancellationToken cancellationToken, bool includeDeleted = false)
    {
        var query = dbContext.PersonActivityTypes.AsNoTracking();
        if (!includeDeleted) query = query.Where(type => !type.IsDeleted);
        if (!includeInactive)
        {
            query = query.Where(type => type.IsActive);
        }

        return await query
            .OrderBy(type => type.Name)
            .ThenBy(type => type.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<PersonActivityPeriod?> FindPeriodByIdAsync(
        Guid periodId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.PersonActivityPeriods.FirstOrDefaultAsync(
            period => period.Id == periodId && (includeDeleted || !period.IsDeleted),
            cancellationToken);

    public void AddPeriod(PersonActivityPeriod period) =>
        dbContext.PersonActivityPeriods.Add(period);

    public async Task<IReadOnlyList<PersonActivityPeriod>> ListPeriodsByPersonAsync(
        Guid personId, CancellationToken cancellationToken) =>
        await dbContext.PersonActivityPeriods.AsNoTracking()
            .Where(period => period.PersonId == personId && !period.IsDeleted)
            .OrderBy(period => period.CreatedAt)
            .ThenBy(period => period.Id)
            .ToListAsync(cancellationToken);

    public Task<PersonDefaultRole?> FindDefaultRoleAsync(
        Guid personId, Guid roleId, bool includeDeleted,
        CancellationToken cancellationToken) =>
        dbContext.PersonDefaultRoles.FirstOrDefaultAsync(
            defaultRole => defaultRole.PersonId == personId &&
                           defaultRole.RoleId == roleId &&
                           (includeDeleted || !defaultRole.IsDeleted),
            cancellationToken);

    public void AddDefaultRole(PersonDefaultRole defaultRole) =>
        dbContext.PersonDefaultRoles.Add(defaultRole);

    public async Task<IReadOnlyList<PersonDefaultRole>> ListDefaultRolesByPersonAsync(
        Guid personId, CancellationToken cancellationToken) =>
        await dbContext.PersonDefaultRoles.AsNoTracking()
            .Where(defaultRole => defaultRole.PersonId == personId &&
                                  !defaultRole.IsDeleted)
            .OrderBy(defaultRole => defaultRole.DisplayOrder ?? int.MaxValue)
            .ThenBy(defaultRole => defaultRole.CreatedAt)
            .ThenBy(defaultRole => defaultRole.Id)
            .ToListAsync(cancellationToken);
}

public sealed class AliasStore(CatalogDbContext dbContext) : IAliasStore
{
    public Task<PersonAlias?> FindPersonAliasByIdAsync(
        Guid aliasId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.PersonAliases.FirstOrDefaultAsync(
            alias => alias.Id == aliasId && (includeDeleted || !alias.IsDeleted),
            cancellationToken);

    public void AddPersonAlias(PersonAlias alias) => dbContext.PersonAliases.Add(alias);

    public async Task<IReadOnlyList<PersonAlias>> ListPersonAliasesAsync(
        Guid personId, CancellationToken cancellationToken, bool includeDeleted = false) =>
        await dbContext.PersonAliases.AsNoTracking()
            .Where(alias => alias.PersonId == personId && (includeDeleted || !alias.IsDeleted))
            .OrderBy(alias => alias.DisplayOrder ?? int.MaxValue)
            .ThenBy(alias => alias.Alias)
            .ThenBy(alias => alias.Id)
            .ToListAsync(cancellationToken);

    public Task<int> CountLivePersonAliasesWithNormalizedAsync(
        string normalizedAlias, Guid excludePersonId,
        CancellationToken cancellationToken) =>
        dbContext.PersonAliases.CountAsync(
            alias => alias.NormalizedAlias == normalizedAlias &&
                     alias.PersonId != excludePersonId && !alias.IsDeleted,
            cancellationToken);

    public async Task<IReadOnlySet<string>> ListAmbiguousPersonAliasNamesAsync(
        IReadOnlyCollection<string> normalizedAliases, Guid excludePersonId,
        CancellationToken cancellationToken) =>
        (await dbContext.PersonAliases.AsNoTracking()
            .Where(alias => normalizedAliases.Contains(alias.NormalizedAlias) &&
                            alias.PersonId != excludePersonId && !alias.IsDeleted)
            .Select(alias => alias.NormalizedAlias)
            .Distinct()
            .ToListAsync(cancellationToken))
        .ToHashSet(StringComparer.Ordinal);

    public Task<ArtistAlias?> FindArtistAliasByIdAsync(
        Guid aliasId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.ArtistAliases.FirstOrDefaultAsync(
            alias => alias.Id == aliasId && (includeDeleted || !alias.IsDeleted),
            cancellationToken);

    public void AddArtistAlias(ArtistAlias alias) => dbContext.ArtistAliases.Add(alias);

    public async Task<IReadOnlyList<ArtistAlias>> ListArtistAliasesAsync(
        Guid artistId, CancellationToken cancellationToken, bool includeDeleted = false) =>
        await dbContext.ArtistAliases.AsNoTracking()
            .Where(alias => alias.ArtistId == artistId && (includeDeleted || !alias.IsDeleted))
            .OrderBy(alias => alias.DisplayOrder ?? int.MaxValue)
            .ThenBy(alias => alias.Alias)
            .ThenBy(alias => alias.Id)
            .ToListAsync(cancellationToken);

    public Task<int> CountLiveArtistAliasesWithNormalizedAsync(
        string normalizedAlias, Guid excludeArtistId,
        CancellationToken cancellationToken) =>
        dbContext.ArtistAliases.CountAsync(
            alias => alias.NormalizedAlias == normalizedAlias &&
                     alias.ArtistId != excludeArtistId && !alias.IsDeleted,
            cancellationToken);

    public async Task<IReadOnlySet<string>> ListAmbiguousArtistAliasNamesAsync(
        IReadOnlyCollection<string> normalizedAliases, Guid excludeArtistId,
        CancellationToken cancellationToken) =>
        (await dbContext.ArtistAliases.AsNoTracking()
            .Where(alias => normalizedAliases.Contains(alias.NormalizedAlias) &&
                            alias.ArtistId != excludeArtistId && !alias.IsDeleted)
            .Select(alias => alias.NormalizedAlias)
            .Distinct()
            .ToListAsync(cancellationToken))
        .ToHashSet(StringComparer.Ordinal);

    public async Task<IReadOnlyList<(Guid Id, string Name)>>
        ListLivePersonNamesAsync(CancellationToken cancellationToken)
    {
        var rows = await dbContext.Persons.AsNoTracking()
            .Where(person => !person.IsDeleted)
            .Select(person => new { person.Id, person.BirthName })
            .ToListAsync(cancellationToken);
        return rows.Select(row => (row.Id, row.BirthName)).ToList();
    }

    public async Task<IReadOnlyList<(Guid Id, string Name)>>
        ListLiveArtistNamesAsync(CancellationToken cancellationToken)
    {
        var rows = await dbContext.Artists.AsNoTracking()
            .Where(artist => !artist.IsDeleted)
            .Select(artist => new { artist.Id, artist.Name })
            .ToListAsync(cancellationToken);
        return rows.Select(row => (row.Id, row.Name)).ToList();
    }
}
