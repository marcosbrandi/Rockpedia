using Microsoft.EntityFrameworkCore;
using Npgsql;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Auditing;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

/// <summary>
/// Commits a catalog mutation and its Q9 audit event in one transaction.
/// On PostgreSQL an advisory transaction lock serializes audit writers so
/// sequence allocation and hash chaining cannot fork; optimistic
/// concurrency (xmin) and uniqueness failures become typed conflicts.
/// </summary>
public sealed class CatalogUnitOfWork(CatalogDbContext dbContext) : ICatalogUnitOfWork
{
    private const long AuditChainLockKey = 727_272_727;

    public async Task CommitAsync(AuditEntry auditEntry, CancellationToken cancellationToken)
    {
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
                await AppendAuditEventAsync(auditEntry, cancellationToken);
                await dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            else
            {
                await AppendAuditEventAsync(auditEntry, cancellationToken);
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

    private async Task AppendAuditEventAsync(
        AuditEntry auditEntry,
        CancellationToken cancellationToken)
    {
        var lastEvent = await dbContext.AuditEvents
            .AsNoTracking()
            .OrderByDescending(auditEvent => auditEvent.Sequence)
            .FirstOrDefaultAsync(cancellationToken);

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
    }
}
