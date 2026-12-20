using Rockpedia.Application.CatalogReferences;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Catalog;

namespace Rockpedia.Application.Tests.CatalogReferences;

public sealed class CatalogReferenceHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    private readonly FakeStore _store = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly ActorContext _admin = ActorContext.Admin("admin-1", Guid.CreateVersion7());
    private readonly ActorContext _visitor = ActorContext.Visitor(Guid.CreateVersion7());
    private readonly Guid _targetId = Guid.CreateVersion7();
    private readonly Source _source = Source.Create("Official album booklet", SourceType.Book,
        "Publisher", 1970, null, Now);
    private readonly CatalogReferenceCommandHandlers _commands;
    private readonly CatalogReferenceQueryHandlers _queries;

    public CatalogReferenceHandlerTests()
    {
        _store.Sources.Add(_source);
        _store.VisibleTargets.Add(("artist", _targetId));
        _commands = new CatalogReferenceCommandHandlers(_store, _unitOfWork, new FixedTimeProvider(Now));
        _queries = new CatalogReferenceQueryHandlers(_store);
    }

    [Fact]
    public async Task CreateReference_AdminOnly_AndAudited()
    {
        var denied = await _commands.HandleAsync(
            new CreateCatalogReferenceCommand(_visitor, _source.Id, "artist", _targetId, null, null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Forbidden, denied.Status);
        Assert.Contains(_unitOfWork.Committed,
            entry => entry.EntityType == nameof(CatalogReference) &&
                     entry.Outcome == AuditOutcome.Failed &&
                     entry.Operation == "create");

        var created = await CreateAsync();
        Assert.Equal("artist", created.TargetType);
        Assert.Equal(_targetId, created.TargetId);
        Assert.Contains(_unitOfWork.Committed,
            entry => entry.EntityType == nameof(CatalogReference) && entry.Operation == "create");
    }

    [Fact]
    public async Task CreateReference_UnknownTargetOrInactiveSource_IsRejected()
    {
        var unknown = await _commands.HandleAsync(
            new CreateCatalogReferenceCommand(_admin, _source.Id, "person", Guid.CreateVersion7(), null, null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.NotFound, unknown.Status);

        _source.Deactivate(Now);
        var inactive = await _commands.HandleAsync(
            new CreateCatalogReferenceCommand(_admin, _source.Id, "artist", _targetId, null, null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, inactive.Status);
    }

    [Fact]
    public async Task CreateReference_DuplicateActiveConflicts_DeletedLinkIsReused()
    {
        var created = await CreateAsync();
        var duplicate = await CreateAsyncResult();
        Assert.Equal(UseCaseStatus.Conflict, duplicate.Status);

        var deleted = await _commands.HandleAsync(
            new DeleteCatalogReferenceCommand(_admin, created.Id), CancellationToken.None);
        Assert.True(deleted.IsSuccess);

        var reused = await CreateAsync();
        Assert.Equal(created.Id, reused.Id);
        Assert.False(reused.IsDeleted);
        Assert.Contains(_unitOfWork.Committed,
            entry => entry.EntityType == nameof(CatalogReference) && entry.Operation == "restore_and_reuse");
    }

    [Fact]
    public async Task RestoreReference_RequiresLiveSourceAndTarget_AndAvoidsActiveDuplicate()
    {
        var first = await CreateAsync();
        await _commands.HandleAsync(new DeleteCatalogReferenceCommand(_admin, first.Id), CancellationToken.None);
        _source.Deactivate(Now);
        var inactiveSource = await _commands.HandleAsync(
            new RestoreCatalogReferenceCommand(_admin, first.Id), CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, inactiveSource.Status);

        _source.Activate(Now.AddMinutes(1));
        _source.SoftDelete(Now.AddMinutes(2));
        var deletedSource = await _commands.HandleAsync(
            new RestoreCatalogReferenceCommand(_admin, first.Id), CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, deletedSource.Status);

        _source.Restore(Now.AddMinutes(3));
        _store.VisibleTargets.Remove(("artist", _targetId));
        var deletedTarget = await _commands.HandleAsync(
            new RestoreCatalogReferenceCommand(_admin, first.Id), CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, deletedTarget.Status);
    }

    [Fact]
    public async Task PublicQueryReturnsOnlyVisibleActiveReferences_AdminCanRequestDeleted()
    {
        var created = await CreateAsync();
        var publicRows = await _queries.HandleAsync(
            new ListCatalogReferencesQuery(_visitor, "artist", _targetId), CancellationToken.None);
        Assert.True(publicRows.IsSuccess);
        Assert.Single(publicRows.Value!);

        await _commands.HandleAsync(new DeleteCatalogReferenceCommand(_admin, created.Id), CancellationToken.None);
        var visitorDeleted = await _queries.HandleAsync(
            new ListCatalogReferencesQuery(_visitor, "artist", _targetId, IncludeDeleted: true),
            CancellationToken.None);
        Assert.Empty(visitorDeleted.Value!);

        var adminDeleted = await _queries.HandleAsync(
            new ListCatalogReferencesQuery(_admin, "artist", _targetId, IncludeDeleted: true),
            CancellationToken.None);
        Assert.True(Assert.Single(adminDeleted.Value!).IsDeleted);
    }

    private async Task<CatalogReferenceResult> CreateAsync()
    {
        var result = await CreateAsyncResult();
        Assert.True(result.IsSuccess);
        return result.Value!;
    }

    private Task<UseCaseResult<CatalogReferenceResult>> CreateAsyncResult() =>
        _commands.HandleAsync(new CreateCatalogReferenceCommand(
            _admin, _source.Id, "artist", _targetId, "Supports formation date", "page 12"),
            CancellationToken.None);

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeStore : ICatalogReferenceStore
    {
        public List<CatalogReference> References { get; } = [];
        public List<Source> Sources { get; } = [];
        public HashSet<(string Type, Guid Id)> VisibleTargets { get; } = [];

        public Task<CatalogReferenceRow?> FindAsync(Guid id, bool includeDeleted, CancellationToken ct)
        {
            var item = References.FirstOrDefault(x => x.Id == id && (includeDeleted || !x.IsDeleted));
            var source = item is null ? null : Sources.FirstOrDefault(x => x.Id == item.SourceId);
            return Task.FromResult(item is null || source is null ? null : new CatalogReferenceRow(item, source));
        }

        public Task<CatalogReferenceRow?> FindBySourceAndTargetAsync(
            Guid sourceId, string targetType, Guid targetId, bool includeDeleted, CancellationToken ct)
        {
            var item = References.FirstOrDefault(x => x.SourceId == sourceId &&
                x.TargetType == targetType && x.TargetId == targetId &&
                (includeDeleted || !x.IsDeleted));
            var source = item is null ? null : Sources.FirstOrDefault(x => x.Id == item.SourceId);
            return Task.FromResult(item is null || source is null ? null : new CatalogReferenceRow(item, source));
        }

        public void Add(CatalogReference reference) => References.Add(reference);

        public Task<IReadOnlyList<CatalogReferenceRow>> ListByTargetAsync(
            string targetType, Guid targetId, bool includeDeleted, bool isAdmin, CancellationToken ct)
        {
            IReadOnlyList<CatalogReferenceRow> rows = References
                .Where(x => x.TargetType == targetType && x.TargetId == targetId &&
                    (includeDeleted || !x.IsDeleted))
                .Join(Sources.Where(s => !s.IsDeleted && (isAdmin || s.IsActive)),
                    x => x.SourceId, s => s.Id, (x, s) => new CatalogReferenceRow(x, s)).ToList();
            return Task.FromResult(rows);
        }

        public Task<bool> TargetIsVisibleAsync(string targetType, Guid targetId, bool isAdmin, CancellationToken ct) =>
            Task.FromResult(VisibleTargets.Contains((targetType, targetId)));

        public Task<Source?> FindSourceAsync(Guid sourceId, CancellationToken ct) =>
            Task.FromResult(Sources.FirstOrDefault(x => x.Id == sourceId && !x.IsDeleted));
    }

    private sealed class FakeUnitOfWork : ICatalogUnitOfWork
    {
        public List<AuditEntry> Committed { get; } = [];
        public Task CommitAsync(AuditEntry auditEntry, CancellationToken ct)
        {
            Committed.Add(auditEntry);
            return Task.CompletedTask;
        }
        public Task RecordFailedAttemptAsync(AuditEntry auditEntry, CancellationToken ct)
        {
            Committed.Add(auditEntry);
            return Task.CompletedTask;
        }
    }
}
