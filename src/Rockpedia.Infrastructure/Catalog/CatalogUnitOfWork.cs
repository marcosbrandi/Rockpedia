using Microsoft.EntityFrameworkCore;
using Npgsql;
using Rockpedia.Application.Common;
using Rockpedia.Application.Dashboard;
using Rockpedia.Domain.Auditing;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

/// <summary>
/// Commits a catalog mutation and its Q9 audit event in one transaction.
/// On PostgreSQL an advisory transaction lock serializes audit writers so
/// sequence allocation and hash chaining cannot fork; optimistic
/// concurrency (xmin) and uniqueness failures become typed conflicts.
/// This is the central write path for catalog, community and
/// ingestion-promotion writes, so it is also the live-dashboard hook:
/// after a successful commit whose audit outcome is
/// <see cref="AuditOutcome.Succeeded"/> it signals
/// <see cref="IDashboardChangeNotifier"/>. Failed attempts (which also
/// commit through here via <see cref="RecordFailedAttemptAsync"/>) and
/// rolled-back outcomes never notify, and a notification failure never
/// fails the write. The notifier is optional so existing constructions
/// and hosts without live updates keep working unchanged.
/// </summary>
public sealed class CatalogUnitOfWork(
    CatalogDbContext dbContext,
    IDashboardChangeNotifier? dashboardChangeNotifier = null) : ICatalogUnitOfWork
{
    private const long AuditChainLockKey = 727_272_727;

    private readonly IDashboardChangeNotifier _dashboardChangeNotifier =
        dashboardChangeNotifier ?? NullDashboardChangeNotifier.Instance;

    public Task CommitAsync(AuditEntry auditEntry, CancellationToken cancellationToken) =>
        CommitAsync(new[] { auditEntry }, cancellationToken);

    public async Task CommitAsync(IReadOnlyList<AuditEntry> auditEntries, CancellationToken cancellationToken)
    {
        if (auditEntries.Count == 0) throw new ArgumentException("Audit entries are required.", nameof(auditEntries));
        try
        {
            if (dbContext.Database.IsNpgsql())
            {
                await using var transaction =
                    await dbContext.Database.BeginTransactionAsync(cancellationToken);
                await dbContext.Database.ExecuteSqlRawAsync(
                    "SELECT pg_advisory_xact_lock({0})",
                    [AuditChainLockKey],
                    cancellationToken);
                await AppendAuditEventsAsync(auditEntries, cancellationToken);
                await dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            else
            {
                await AppendAuditEventsAsync(auditEntries, cancellationToken);
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException(
                $"The record was changed by another operation. Reload and retry. ({exception.Message})");
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: "23505" })
        {
            throw new CatalogConflictException(
                "The operation conflicts with an existing record (uniqueness constraint).");
        }

        if (auditEntries.Any(entry => entry.Outcome == AuditOutcome.Succeeded))
        {
            try
            {
                _dashboardChangeNotifier.NotifyDashboardChanged();
            }
            catch (Exception)
            {
                // Live-dashboard notification is best-effort only; the
                // write already committed and must not fail because of it.
            }
        }
    }

    public async Task RecordFailedAttemptAsync(
        AuditEntry auditEntry,
        CancellationToken cancellationToken)
    {
        // Discard any pending mutation tracking from the failed attempt;
        // only the audit event is written.
        dbContext.ChangeTracker.Clear();
        await CommitAsync(auditEntry, cancellationToken);
    }

    private async Task AppendAuditEventsAsync(
        IReadOnlyList<AuditEntry> auditEntries,
        CancellationToken cancellationToken)
    {
        var lastEvent = await dbContext.AuditEvents
            .AsNoTracking()
            .OrderByDescending(auditEvent => auditEvent.Sequence)
            .FirstOrDefaultAsync(cancellationToken);

        foreach (var auditEntry in auditEntries)
        {
            var auditEvent = AuditEvent.Create(
                sequence: (lastEvent?.Sequence ?? 0) + 1,
                auditEntry.OccurredAtUtc,
                auditEntry.Actor.ActorType,
                auditEntry.Actor.ActorId,
                auditEntry.Actor.CorrelationId,
                auditEntry.EntityType,
                auditEntry.EntityId,
                auditEntry.Operation,
                auditEntry.BeforeJson,
                auditEntry.AfterJson,
                auditEntry.Outcome,
                auditEntry.FailureReason,
                previousHash: lastEvent?.RowHash ?? AuditEvent.GenesisHash);

            dbContext.AuditEvents.Add(auditEvent);
            lastEvent = auditEvent;
        }
    }
}
