using Rockpedia.Application.Common;
using Rockpedia.Application.Dashboard;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Community;
using Rockpedia.Domain.Auditing;

namespace Rockpedia.Application.Tests.Dashboard;

public sealed class RankingSettingsHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

    private sealed class FakeSettingsStore(List<RankingThresholdTier> tiers)
        : IRankingThresholdTierStore
    {
        public Task<IReadOnlyList<RankingThresholdTier>> ListAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<RankingThresholdTier>>(tiers);
    }

    private sealed class FakeDashboardStore(DashboardSnapshot snapshot)
        : IDashboardStore
    {
        public Task<DashboardSnapshot> LoadAsync(CancellationToken cancellationToken) =>
            Task.FromResult(snapshot);
    }

    private sealed class FakeUnitOfWork : ICatalogUnitOfWork
    {
        public List<AuditEntry> Commits { get; } = [];
        public Task CommitAsync(AuditEntry auditEntry, CancellationToken cancellationToken)
        {
            Commits.Add(auditEntry);
            return Task.CompletedTask;
        }
        public Task RecordFailedAttemptAsync(AuditEntry auditEntry, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static List<RankingThresholdTier> CreateTiers() =>
    [
        RankingThresholdTier.Create(1, 0, 0, 1, Now),
        RankingThresholdTier.Create(2, 50, 100, 2, Now),
        RankingThresholdTier.Create(3, 200, 500, 3, Now),
        RankingThresholdTier.Create(4, 500, 1500, 5, Now),
        RankingThresholdTier.Create(5, 1000, 5000, 10, Now)
    ];

    private static List<RankingThresholdTierInput> Inputs() =>
    [
        new(1, 0, 0, 1),
        new(2, 50, 100, 2),
        new(3, 200, 500, 3),
        new(4, 500, 1500, 5),
        new(5, 1000, 5000, 10)
    ];

    private static DashboardSnapshot EmptySnapshot(IReadOnlyList<RankingThresholdTier> tiers) =>
        new([], [], [], [], [], [], [], [], [], [], [], [], [], [], [], 0, tiers);

    [Fact]
    public async Task Save_ValidatesOrderingAndPersistsAudit()
    {
        var tiers = CreateTiers();
        var unitOfWork = new FakeUnitOfWork();
        var handlers = new RankingSettingsHandlers(
            new FakeSettingsStore(tiers),
            new FakeDashboardStore(EmptySnapshot(tiers)),
            unitOfWork, new FixedTimeProvider());
        var inputs = Inputs();
        inputs[2] = new RankingThresholdTierInput(3, 250, 600, 4);

        var result = await handlers.HandleAsync(
            new SaveRankingSettingsCommand(
                ActorContext.Admin("admin", Guid.CreateVersion7()), inputs),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(250, result.Value![2].MinimumRegisteredUsers);
        Assert.Single(unitOfWork.Commits);
        Assert.Equal("RankingSettings", unitOfWork.Commits[0].EntityType);
    }

    [Fact]
    public async Task Save_RejectsNonIncreasingTiers()
    {
        var tiers = CreateTiers();
        var unitOfWork = new FakeUnitOfWork();
        var handlers = new RankingSettingsHandlers(
            new FakeSettingsStore(tiers),
            new FakeDashboardStore(EmptySnapshot(tiers)),
            unitOfWork, new FixedTimeProvider());
        var inputs = Inputs();
        inputs[3] = new RankingThresholdTierInput(4, 150, 400, 2);

        var result = await handlers.HandleAsync(
            new SaveRankingSettingsCommand(
                ActorContext.Admin("admin", Guid.CreateVersion7()), inputs),
            CancellationToken.None);

        Assert.Equal(UseCaseStatus.ValidationFailed, result.Status);
        Assert.Empty(unitOfWork.Commits);
    }

    [Fact]
    public async Task Preview_UsesUnsavedThresholdsWithoutPersisting()
    {
        var tiers = CreateTiers();
        var unitOfWork = new FakeUnitOfWork();
        var handlers = new RankingSettingsHandlers(
            new FakeSettingsStore(tiers),
            new FakeDashboardStore(EmptySnapshot(tiers)),
            unitOfWork, new FixedTimeProvider());
        var inputs = Inputs();
        inputs[0] = new RankingThresholdTierInput(1, 0, 0, 2);
        inputs[1] = new RankingThresholdTierInput(2, 50, 100, 3);
        inputs[2] = new RankingThresholdTierInput(3, 200, 500, 4);
        inputs[3] = new RankingThresholdTierInput(4, 500, 1500, 5);

        var result = await handlers.HandleAsync(
            new PreviewRankingSettingsQuery(
                ActorContext.Admin("admin", Guid.CreateVersion7()), inputs),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value!.CurrentMinimumVotes);
        Assert.Equal(2, result.Value.ProposedMinimumVotes);
        Assert.Empty(unitOfWork.Commits);
    }
}
