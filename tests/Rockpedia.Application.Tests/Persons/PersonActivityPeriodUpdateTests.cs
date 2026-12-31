using Rockpedia.Application.Common;
using Rockpedia.Application.Persons;
using Rockpedia.Application.Roles;
using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.Tests.Persons;

public sealed class PersonActivityPeriodUpdateTests
{
    private static readonly ActorContext Admin =
        ActorContext.Admin("admin-1", Guid.CreateVersion7());
    private static readonly DateTimeOffset Now =
        new(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);

    private readonly ActivityStore _activity = new();
    private readonly UnitOfWork _work = new();

    private PersonActivityCommandHandlers Handler => new(
        _activity, new PersonStore(), new RoleStore(), _work, TimeProvider.System);

    [Fact]
    public async Task Update_ChangesTypeDatesOngoingAndNote()
    {
        var type = PersonActivityType.Create("performing", "Performing", Now);
        _activity.Types.Add(type);
        var period = PersonActivityPeriod.Create(
            Guid.CreateVersion7(), null, PartialDate.Parse("1968"),
            PartialDate.Parse("1979"), isOngoing: false, note: "old", Now);
        _activity.Periods.Add(period);

        var result = await Handler.HandleAsync(
            new UpdatePersonActivityPeriodCommand(
                Admin, period.Id, type.Id,
                new PartialDateInput("1970", "circa"), EndDate: null,
                IsOngoing: true, Note: "  still active  "),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(type.Id, result.Value!.ActivityTypeId);
        Assert.Equal("1970", result.Value.StartDate!.Value);
        Assert.Equal("circa", result.Value.StartDate.Precision);
        Assert.Null(result.Value.EndDate);
        Assert.True(result.Value.IsOngoing);
        Assert.Equal("still active", result.Value.Note);
        Assert.Single(_work.Entries);
    }

    [Fact]
    public async Task Update_WithInactiveType_IsRejectedBeforeMutation()
    {
        var type = PersonActivityType.Create("performing", "Performing", Now);
        type.Deactivate(Now);
        _activity.Types.Add(type);
        var period = PersonActivityPeriod.Create(
            Guid.CreateVersion7(), null, PartialDate.Parse("1968"),
            endDate: null, isOngoing: false, note: null, Now);
        _activity.Periods.Add(period);

        var result = await Handler.HandleAsync(
            new UpdatePersonActivityPeriodCommand(
                Admin, period.Id, type.Id, StartDate: null, EndDate: null,
                IsOngoing: false, Note: null),
            CancellationToken.None);

        Assert.Equal(UseCaseStatus.ValidationFailed, result.Status);
        Assert.Null(period.ActivityTypeId);
        Assert.Empty(_work.Entries);
    }

    [Fact]
    public async Task Update_OngoingWithEndDate_IsRejected()
    {
        var period = PersonActivityPeriod.Create(
            Guid.CreateVersion7(), null, PartialDate.Parse("1968"),
            endDate: null, isOngoing: false, note: null, Now);
        _activity.Periods.Add(period);

        var result = await Handler.HandleAsync(
            new UpdatePersonActivityPeriodCommand(
                Admin, period.Id, ActivityTypeId: null,
                new PartialDateInput("1968"), new PartialDateInput("1979"),
                IsOngoing: true, Note: null),
            CancellationToken.None);

        Assert.Equal(UseCaseStatus.ValidationFailed, result.Status);
        Assert.False(period.IsOngoing);
    }

    private sealed class ActivityStore : IPersonActivityStore
    {
        public List<PersonActivityType> Types { get; } = [];
        public List<PersonActivityPeriod> Periods { get; } = [];
        public Task<PersonActivityType?> FindTypeByIdAsync(
            Guid id, bool includeDeleted, CancellationToken ct) =>
            Task.FromResult(Types.FirstOrDefault(
                t => t.Id == id && (includeDeleted || !t.IsDeleted)));
        public void AddType(PersonActivityType type) => Types.Add(type);
        public Task<IReadOnlyList<PersonActivityType>> ListTypesAsync(
            bool includeInactive, CancellationToken ct, bool includeDeleted = false) =>
            Task.FromResult<IReadOnlyList<PersonActivityType>>(Types);
        public Task<PersonActivityPeriod?> FindPeriodByIdAsync(
            Guid id, bool includeDeleted, CancellationToken ct) =>
            Task.FromResult(Periods.FirstOrDefault(
                p => p.Id == id && (includeDeleted || !p.IsDeleted)));
        public void AddPeriod(PersonActivityPeriod period) => Periods.Add(period);
        public Task<IReadOnlyList<PersonActivityPeriod>> ListPeriodsByPersonAsync(
            Guid personId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<PersonActivityPeriod>>(
                Periods.Where(p => p.PersonId == personId).ToList());
        public Task<PersonDefaultRole?> FindDefaultRoleAsync(
            Guid personId, Guid roleId, bool includeDeleted, CancellationToken ct) =>
            Task.FromResult<PersonDefaultRole?>(null);
        public void AddDefaultRole(PersonDefaultRole defaultRole) { }
        public Task<IReadOnlyList<PersonDefaultRole>> ListDefaultRolesByPersonAsync(
            Guid personId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<PersonDefaultRole>>([]);
    }

    private sealed class PersonStore : IPersonStore
    {
        public Task<Person?> FindByIdAsync(Guid id, bool includeDeleted, CancellationToken ct) =>
            Task.FromResult<Person?>(null);
        public void Add(Person person) { }
        public Task<(IReadOnlyList<Person> Items, int TotalCount)> SearchAsync(
            string? term, bool unpublished, int page, int size, CancellationToken ct) =>
            Task.FromResult<(IReadOnlyList<Person>, int)>(([], 0));
        public Task<Person?> FindLiveByArtistIdAsync(Guid id, CancellationToken ct) =>
            Task.FromResult<Person?>(null);
        public Task<IReadOnlyList<Person>> ListByIdsAsync(
            IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Person>>([]);
    }

    private sealed class RoleStore : IRoleStore
    {
        public Task<Role?> FindByIdAsync(Guid id, bool includeDeleted, CancellationToken ct) =>
            Task.FromResult<Role?>(null);
        public void Add(Role role) { }
        public Task<IReadOnlyList<Role>> ListAsync(
            bool includeInactive, CancellationToken ct, bool includeDeleted = false) =>
            Task.FromResult<IReadOnlyList<Role>>([]);
        public Task<Role?> FindLiveByNormalizedNameAsync(string name, CancellationToken ct) =>
            Task.FromResult<Role?>(null);
        public Task<Role?> FindLiveBySlugAsync(string slug, CancellationToken ct) =>
            Task.FromResult<Role?>(null);
        public Task<IReadOnlyList<RoleContext>> ListContextsAsync(
            Guid roleId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<RoleContext>>([]);
        public Task<IReadOnlyList<RoleContext>> ListAllContextsAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<RoleContext>>([]);
        public Task<RoleContext?> FindContextAsync(
            Guid roleId, string context, bool includeDeleted, CancellationToken ct) =>
            Task.FromResult<RoleContext?>(null);
        public void AddContext(RoleContext roleContext) { }
        public Task<RoleAlias?> FindAliasByIdAsync(
            Guid id, bool includeDeleted, CancellationToken ct) =>
            Task.FromResult<RoleAlias?>(null);
        public void AddAlias(RoleAlias alias) { }
        public Task<IReadOnlyList<RoleAlias>> ListAliasesAsync(
            Guid roleId, CancellationToken ct, bool includeDeleted = false) =>
            Task.FromResult<IReadOnlyList<RoleAlias>>([]);
        public Task<int> CountLiveAliasesWithNormalizedAsync(
            string normalizedAlias, Guid excludeRoleId, CancellationToken ct) =>
            Task.FromResult(0);
        public Task<IReadOnlySet<string>> ListAmbiguousAliasNamesAsync(
            IReadOnlyCollection<string> normalizedAliases, Guid excludeRoleId,
            CancellationToken ct) =>
            Task.FromResult<IReadOnlySet<string>>(new HashSet<string>());
    }

    private sealed class UnitOfWork : ICatalogUnitOfWork
    {
        public List<AuditEntry> Entries { get; } = [];
        public Task CommitAsync(AuditEntry entry, CancellationToken ct)
        {
            Entries.Add(entry);
            return Task.CompletedTask;
        }
        public Task RecordFailedAttemptAsync(AuditEntry entry, CancellationToken ct) =>
            Task.CompletedTask;
    }
}
