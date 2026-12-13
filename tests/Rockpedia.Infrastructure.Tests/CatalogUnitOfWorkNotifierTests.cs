using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Common;
using Rockpedia.Application.Dashboard;
using Rockpedia.Domain.Auditing;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

/// <summary>
/// Live-dashboard hook on the central write path: the notifier fires
/// after a successful commit with a Succeeded audit outcome only —
/// never for failed attempts (which commit through the same unit of
/// work) or rolled-back outcomes — and a throwing notifier never fails
/// the write.
/// </summary>
public sealed class CatalogUnitOfWorkNotifierTests
{
    private sealed class CountingNotifier : IDashboardChangeNotifier
    {
        public int Count { get; private set; }

        public void NotifyDashboardChanged() => Count++;
    }

    private sealed class ThrowingNotifier : IDashboardChangeNotifier
    {
        public void NotifyDashboardChanged() =>
            throw new InvalidOperationException("Notification transport is down.");
    }

    private static CatalogDbContext CreateContext() => new(
        new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.CreateVersion7().ToString())
            .Options);

    private static AuditEntry Entry(AuditOutcome outcome) => new(
        ActorContext.Admin("admin-1", Guid.CreateVersion7()),
        DateTimeOffset.UtcNow,
        "Artist",
        Guid.CreateVersion7(),
        "create",
        BeforeJson: null,
        AfterJson: "{}",
        outcome,
        outcome == AuditOutcome.Succeeded ? null : "Validation failed.");

    [Fact]
    public async Task SucceededCommit_NotifiesOnce()
    {
        await using var dbContext = CreateContext();
        var notifier = new CountingNotifier();
        var unitOfWork = new CatalogUnitOfWork(dbContext, notifier);

        await unitOfWork.CommitAsync(Entry(AuditOutcome.Succeeded), CancellationToken.None);

        Assert.Equal(1, notifier.Count);
        Assert.Equal(1, await dbContext.AuditEvents.CountAsync());
    }

    [Fact]
    public async Task FailedAttempt_DoesNotNotify()
    {
        await using var dbContext = CreateContext();
        var notifier = new CountingNotifier();
        var unitOfWork = new CatalogUnitOfWork(dbContext, notifier);

        await unitOfWork.RecordFailedAttemptAsync(
            Entry(AuditOutcome.Failed), CancellationToken.None);

        Assert.Equal(0, notifier.Count);
        Assert.Equal(1, await dbContext.AuditEvents.CountAsync());
    }

    [Fact]
    public async Task RolledBackCommit_DoesNotNotify()
    {
        await using var dbContext = CreateContext();
        var notifier = new CountingNotifier();
        var unitOfWork = new CatalogUnitOfWork(dbContext, notifier);

        await unitOfWork.CommitAsync(Entry(AuditOutcome.RolledBack), CancellationToken.None);

        Assert.Equal(0, notifier.Count);
    }

    [Fact]
    public async Task ThrowingNotifier_NeverFailsTheWrite()
    {
        await using var dbContext = CreateContext();
        var unitOfWork = new CatalogUnitOfWork(dbContext, new ThrowingNotifier());

        await unitOfWork.CommitAsync(Entry(AuditOutcome.Succeeded), CancellationToken.None);

        Assert.Equal(1, await dbContext.AuditEvents.CountAsync());
    }

    [Fact]
    public async Task WithoutNotifier_CommitStillWorks()
    {
        await using var dbContext = CreateContext();
        var unitOfWork = new CatalogUnitOfWork(dbContext);

        await unitOfWork.CommitAsync(Entry(AuditOutcome.Succeeded), CancellationToken.None);

        Assert.Equal(1, await dbContext.AuditEvents.CountAsync());
    }
}
