namespace Rockpedia.Application.Common;

/// <summary>
/// Commits the pending catalog mutation and its audit event atomically.
/// Implementations allocate the audit sequence and hash chain under a
/// lock so concurrent writers cannot fork the chain.
/// </summary>
public interface ICatalogUnitOfWork
{
    /// <exception cref="ConcurrencyConflictException">A stale write was detected.</exception>
    /// <exception cref="CatalogConflictException">A uniqueness constraint rejected the write.</exception>
    Task CommitAsync(AuditEntry auditEntry, CancellationToken cancellationToken);

    /// <summary>Appends a failed-attempt audit event in its own transaction.</summary>
    Task RecordFailedAttemptAsync(AuditEntry auditEntry, CancellationToken cancellationToken);
}
