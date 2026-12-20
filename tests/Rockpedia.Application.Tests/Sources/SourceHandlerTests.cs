using Rockpedia.Application.Common;
using Rockpedia.Application.Sources;
using Rockpedia.Domain.Catalog;

namespace Rockpedia.Application.Tests.Sources;

public sealed class SourceHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 1, 0, 0, TimeSpan.Zero);

    private readonly FakeSourceStore _store = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly SourceCommandHandlers _commands;
    private readonly SourceQueryHandlers _queries;
    private readonly ActorContext _admin =
        ActorContext.Admin("admin-1", Guid.CreateVersion7());
    private readonly ActorContext _visitor = ActorContext.Visitor(Guid.CreateVersion7());
    private readonly Guid _creditId = Guid.CreateVersion7();

    public SourceHandlerTests()
    {
        _commands = new SourceCommandHandlers(
            _store, _unitOfWork, new FixedTimeProvider(Now));
        _queries = new SourceQueryHandlers(_store);
        _store.VisibleTargets.Add((EvidenceTargetType.TitleCredit, _creditId));
    }

    private async Task<SourceResult> CreateSourceAsync()
    {
        var result = await _commands.HandleAsync(
            new CreateSourceCommand(
                _admin, "Paranoid liner notes", "liner_notes",
                "Warner Bros.", 1970, null),
            CancellationToken.None);
        Assert.True(result.IsSuccess);
        return result.Value!;
    }

    [Fact]
    public async Task CreateSource_AdminOnly_AndAudited()
    {
        var forbidden = await _commands.HandleAsync(
            new CreateSourceCommand(_visitor, "Title", "book", null, null, null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Forbidden, forbidden.Status);

        var created = await CreateSourceAsync();
        Assert.Equal("liner_notes", created.Type);
        Assert.Contains(_unitOfWork.Committed,
            entry => entry.EntityType == nameof(Source) &&
                     entry.Operation == "create");
    }

    [Fact]
    public async Task CreateSource_InvalidTypeOrYear_ValidationFailed()
    {
        var badType = await _commands.HandleAsync(
            new CreateSourceCommand(_admin, "Title", "podcast", null, null, null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, badType.Status);

        var badYear = await _commands.HandleAsync(
            new CreateSourceCommand(_admin, "Title", "book", null, 3000, null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, badYear.Status);
    }

    [Fact]
    public async Task AddEvidence_ThenListByTargetAndSource()
    {
        var source = await CreateSourceAsync();
        var added = await _commands.HandleAsync(
            new AddEvidenceCommand(
                _admin, source.Id, "title_credit", _creditId,
                "credits the producer", "back cover"),
            CancellationToken.None);
        Assert.True(added.IsSuccess);
        Assert.Equal("Paranoid liner notes", added.Value!.SourceTitle);
        Assert.Equal("back cover", added.Value.Locator);
        Assert.Contains(_unitOfWork.Committed,
            entry => entry.EntityType == nameof(Evidence));

        var byTarget = await _queries.HandleAsync(
            new ListEvidenceByTargetQuery(_visitor, "title_credit", _creditId),
            CancellationToken.None);
        Assert.True(byTarget.IsSuccess);
        Assert.Single(byTarget.Value!);

        var bySource = await _queries.HandleAsync(
            new ListEvidenceBySourceQuery(_visitor, source.Id),
            CancellationToken.None);
        Assert.Single(bySource.Value!);
    }

    [Fact]
    public async Task AddEvidence_UnknownTargetOrSource_NotFound()
    {
        var source = await CreateSourceAsync();
        var unknownTarget = await _commands.HandleAsync(
            new AddEvidenceCommand(
                _admin, source.Id, "title_credit", Guid.CreateVersion7(),
                null, null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.NotFound, unknownTarget.Status);

        var unknownSource = await _commands.HandleAsync(
            new AddEvidenceCommand(
                _admin, Guid.CreateVersion7(), "title_credit", _creditId,
                null, null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.NotFound, unknownSource.Status);
    }

    [Fact]
    public async Task DeactivatedSource_HiddenFromPublic_AndRejectsNewEvidence()
    {
        var source = await CreateSourceAsync();
        await _commands.HandleAsync(
            new AddEvidenceCommand(
                _admin, source.Id, "title_credit", _creditId, null, null),
            CancellationToken.None);
        var deactivated = await _commands.HandleAsync(
            new DeactivateSourceCommand(_admin, source.Id), CancellationToken.None);
        Assert.True(deactivated.IsSuccess);

        var publicList = await _queries.HandleAsync(
            new ListSourcesQuery(_visitor, null), CancellationToken.None);
        Assert.Empty(publicList.Value!);
        var adminList = await _queries.HandleAsync(
            new ListSourcesQuery(_admin, null), CancellationToken.None);
        Assert.Single(adminList.Value!);

        var publicEvidence = await _queries.HandleAsync(
            new ListEvidenceByTargetQuery(_visitor, "title_credit", _creditId),
            CancellationToken.None);
        Assert.Empty(publicEvidence.Value!);
        var adminEvidence = await _queries.HandleAsync(
            new ListEvidenceByTargetQuery(_admin, "title_credit", _creditId),
            CancellationToken.None);
        Assert.Single(adminEvidence.Value!);
        Assert.False(adminEvidence.Value![0].SourceIsActive);

        var rejected = await _commands.HandleAsync(
            new AddEvidenceCommand(
                _admin, source.Id, "title_credit", _creditId, null, null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, rejected.Status);
    }

    [Fact]
    public async Task SoftDeletedEvidenceAndSource_AreVisibleOnlyToAdminWhenRequested_AndRestorable()
    {
        var source = await CreateSourceAsync();
        var added = await _commands.HandleAsync(
            new AddEvidenceCommand(
                _admin, source.Id, "title_credit", _creditId, "original note", "page 4"),
            CancellationToken.None);
        Assert.True(added.IsSuccess);

        var deletedEvidence = await _commands.HandleAsync(
            new SoftDeleteEvidenceCommand(_admin, added.Value!.Id),
            CancellationToken.None);
        Assert.True(deletedEvidence.IsSuccess);

        var hiddenByDefault = await _queries.HandleAsync(
            new ListEvidenceByTargetQuery(_admin, "title_credit", _creditId),
            CancellationToken.None);
        Assert.Empty(hiddenByDefault.Value!);

        var visitorCannotRequestDeleted = await _queries.HandleAsync(
            new ListEvidenceByTargetQuery(
                _visitor, "title_credit", _creditId, IncludeDeleted: true),
            CancellationToken.None);
        Assert.Empty(visitorCannotRequestDeleted.Value!);

        var adminCanRequestDeleted = await _queries.HandleAsync(
            new ListEvidenceByTargetQuery(
                _admin, "title_credit", _creditId, IncludeDeleted: true),
            CancellationToken.None);
        var deletedRow = Assert.Single(adminCanRequestDeleted.Value!);
        Assert.True(deletedRow.IsDeleted);

        await _commands.HandleAsync(
            new SoftDeleteSourceCommand(_admin, source.Id), CancellationToken.None);
        var sourceRestoreBlocked = await _commands.HandleAsync(
            new RestoreEvidenceCommand(_admin, added.Value.Id), CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, sourceRestoreBlocked.Status);

        var sourceRestore = await _commands.HandleAsync(
            new RestoreSourceCommand(_admin, source.Id), CancellationToken.None);
        Assert.True(sourceRestore.IsSuccess);

        var restored = await _commands.HandleAsync(
            new RestoreEvidenceCommand(_admin, added.Value.Id), CancellationToken.None);
        Assert.True(restored.IsSuccess);

        var updated = await _commands.HandleAsync(
            new UpdateEvidenceCommand(
                _admin, added.Value.Id, "updated note", "booklet page 5"),
            CancellationToken.None);
        Assert.True(updated.IsSuccess);
        Assert.Equal("updated note", updated.Value!.Note);
        Assert.Equal("booklet page 5", updated.Value.Locator);

        await _commands.HandleAsync(
            new SoftDeleteSourceCommand(_admin, source.Id), CancellationToken.None);
        var sourceDefault = await _queries.HandleAsync(
            new ListSourcesQuery(_admin, null), CancellationToken.None);
        Assert.Empty(sourceDefault.Value!);
        var sourceIncludingDeleted = await _queries.HandleAsync(
            new ListSourcesQuery(_admin, null, IncludeDeleted: true),
            CancellationToken.None);
        Assert.Single(sourceIncludingDeleted.Value!);
    }

    [Fact]
    public async Task EvidenceForUnpublishedTarget_NotFoundForVisitor()
    {
        var source = await CreateSourceAsync();
        var draftCreditId = Guid.CreateVersion7();
        _store.AdminOnlyTargets.Add((EvidenceTargetType.TitleCredit, draftCreditId));
        var added = await _commands.HandleAsync(
            new AddEvidenceCommand(
                _admin, source.Id, "title_credit", draftCreditId, null, null),
            CancellationToken.None);
        Assert.True(added.IsSuccess);

        var visitor = await _queries.HandleAsync(
            new ListEvidenceByTargetQuery(_visitor, "title_credit", draftCreditId),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.NotFound, visitor.Status);

        var admin = await _queries.HandleAsync(
            new ListEvidenceByTargetQuery(_admin, "title_credit", draftCreditId),
            CancellationToken.None);
        Assert.Single(admin.Value!);
    }

    [Fact]
    public async Task DeleteEvidence_RemovesFromLists()
    {
        var source = await CreateSourceAsync();
        var added = await _commands.HandleAsync(
            new AddEvidenceCommand(
                _admin, source.Id, "title_credit", _creditId, null, null),
            CancellationToken.None);
        var deleted = await _commands.HandleAsync(
            new SoftDeleteEvidenceCommand(_admin, added.Value!.Id),
            CancellationToken.None);
        Assert.True(deleted.IsSuccess);

        var listed = await _queries.HandleAsync(
            new ListEvidenceByTargetQuery(_visitor, "title_credit", _creditId),
            CancellationToken.None);
        Assert.Empty(listed.Value!);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeSourceStore : ISourceStore
    {
        public List<Source> Sources { get; } = [];
        public List<Evidence> Evidence { get; } = [];
        public HashSet<(EvidenceTargetType, Guid)> VisibleTargets { get; } = [];
        public HashSet<(EvidenceTargetType, Guid)> AdminOnlyTargets { get; } = [];

        public Task<Source?> FindSourceByIdAsync(
            Guid sourceId, bool includeDeleted, CancellationToken cancellationToken) =>
            Task.FromResult(Sources.FirstOrDefault(source =>
                source.Id == sourceId && (includeDeleted || !source.IsDeleted)));

        public void AddSource(Source source) => Sources.Add(source);

        public Task<IReadOnlyList<Source>> ListSourcesAsync(
            bool includeInactive, string? search, CancellationToken cancellationToken,
            bool includeDeleted = false) =>
            Task.FromResult<IReadOnlyList<Source>>(Sources
                .Where(source => (includeDeleted || !source.IsDeleted) &&
                                 (includeInactive || source.IsActive))
                .ToList());

        public Task<Evidence?> FindEvidenceByIdAsync(
            Guid evidenceId, bool includeDeleted, CancellationToken cancellationToken) =>
            Task.FromResult(Evidence.FirstOrDefault(evidence =>
                evidence.Id == evidenceId && (includeDeleted || !evidence.IsDeleted)));

        public void AddEvidence(Evidence evidence) => Evidence.Add(evidence);

        public Task<IReadOnlyList<EvidenceRow>> ListEvidenceByTargetAsync(
            EvidenceTargetType targetType, Guid targetId,
            bool includeInactiveSources, CancellationToken cancellationToken,
            bool includeDeleted = false) =>
            Task.FromResult<IReadOnlyList<EvidenceRow>>(Rows(
                Evidence.Where(evidence =>
                    evidence.TargetType == targetType &&
                    evidence.TargetId == targetId),
                includeInactiveSources, includeDeleted));

        public Task<IReadOnlyList<EvidenceRow>> ListEvidenceBySourceAsync(
            Guid sourceId, bool includeUnpublishedTargets,
            CancellationToken cancellationToken, bool includeDeleted = false) =>
            Task.FromResult<IReadOnlyList<EvidenceRow>>(Rows(
                Evidence.Where(evidence => evidence.SourceId == sourceId)
                    .Where(evidence => includeUnpublishedTargets ||
                        VisibleTargets.Contains(
                            (evidence.TargetType, evidence.TargetId))),
                includeInactiveSources: true, includeDeleted: includeDeleted));

        public Task<bool> TargetIsVisibleAsync(
            EvidenceTargetType targetType, Guid targetId, bool isAdmin,
            CancellationToken cancellationToken) =>
            Task.FromResult(
                VisibleTargets.Contains((targetType, targetId)) ||
                (isAdmin && AdminOnlyTargets.Contains((targetType, targetId))));

        private List<EvidenceRow> Rows(
            IEnumerable<Evidence> evidence, bool includeInactiveSources,
            bool includeDeleted = false) =>
            evidence
                .Where(item => includeDeleted || !item.IsDeleted)
                .Join(Sources.Where(source =>
                        (includeDeleted || !source.IsDeleted) &&
                        (includeInactiveSources || source.IsActive)),
                    item => item.SourceId, source => source.Id,
                    (item, source) => new EvidenceRow(item, source))
                .ToList();
    }

    private sealed class FakeUnitOfWork : ICatalogUnitOfWork
    {
        public List<AuditEntry> Committed { get; } = [];

        public Task CommitAsync(AuditEntry auditEntry, CancellationToken cancellationToken)
        {
            Committed.Add(auditEntry);
            return Task.CompletedTask;
        }

        public Task RecordFailedAttemptAsync(
            AuditEntry auditEntry, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}
