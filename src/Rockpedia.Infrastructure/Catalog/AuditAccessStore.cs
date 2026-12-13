using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Auditing;
using Rockpedia.Domain.Auditing;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

/// <summary>
/// Audit/access reads over the Q9/Q10 tables. Filters translate to SQL;
/// ordering is sequence-descending for the explorer (newest first) and
/// sequence-ascending for export/chain verification.
/// </summary>
public sealed class AuditAccessStore(CatalogDbContext dbContext) : IAuditAccessStore
{
    public async Task<(IReadOnlyList<AuditEvent> Items, int TotalCount)> QueryAuditEventsAsync(
        AuditEventFilter filter, CancellationToken cancellationToken)
    {
        var query = Filtered(filter);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(e => e.Sequence)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    public Task<AuditEvent?> FindAuditEventAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.AuditEvents.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<IReadOnlyList<AuditEvent>> LoadAuditEventsAsync(
        AuditEventFilter filter, int limit, CancellationToken cancellationToken) =>
        await Filtered(filter)
            .OrderBy(e => e.Sequence)
            .Take(limit)
            .ToListAsync(cancellationToken);

    public async Task AppendAccessLogAsync(
        AccessLogEntry entry, CancellationToken cancellationToken)
    {
        dbContext.AccessLogs.Add(entry);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<AccessLogEntry> Items, int TotalCount)> QueryAccessLogsAsync(
        AccessLogFilter filter, CancellationToken cancellationToken)
    {
        var query = dbContext.AccessLogs.AsNoTracking().AsQueryable();
        if (filter.FromUtc is { } from)
        {
            query = query.Where(e => e.OccurredAtUtc >= from);
        }

        if (filter.ToUtc is { } to)
        {
            query = query.Where(e => e.OccurredAtUtc <= to);
        }

        if (!string.IsNullOrWhiteSpace(filter.Method))
        {
            var method = filter.Method.Trim().ToUpperInvariant();
            query = query.Where(e => e.Method == method);
        }

        if (!string.IsNullOrWhiteSpace(filter.PathContains))
        {
            var path = filter.PathContains.Trim();
            query = query.Where(e => e.PathTemplate.Contains(path));
        }

        if (filter.StatusCode is { } status)
        {
            query = query.Where(e => e.StatusCode == status);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(e => e.OccurredAtUtc)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    public Task<AccessLogEntry?> FindAccessLogAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.AccessLogs.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<IReadOnlyList<AccessLogEntry>> LoadAccessLogsAsync(
        DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken cancellationToken) =>
        await dbContext.AccessLogs.AsNoTracking()
            .Where(e => e.OccurredAtUtc >= fromUtc && e.OccurredAtUtc <= toUtc)
            .OrderBy(e => e.OccurredAtUtc)
            .ToListAsync(cancellationToken);

    private IQueryable<AuditEvent> Filtered(AuditEventFilter filter)
    {
        var query = dbContext.AuditEvents.AsNoTracking().AsQueryable();
        if (filter.FromUtc is { } from)
        {
            query = query.Where(e => e.OccurredAtUtc >= from);
        }

        if (filter.ToUtc is { } to)
        {
            query = query.Where(e => e.OccurredAtUtc <= to);
        }

        if (!string.IsNullOrWhiteSpace(filter.ActorId))
        {
            var actorId = filter.ActorId.Trim();
            query = query.Where(e => e.ActorId == actorId);
        }

        if (Enum.TryParse<AuditActorType>(filter.ActorType, ignoreCase: true, out var actorType))
        {
            query = query.Where(e => e.ActorType == actorType);
        }

        if (!string.IsNullOrWhiteSpace(filter.EntityType))
        {
            var entityType = filter.EntityType.Trim();
            query = query.Where(e => e.EntityType == entityType);
        }

        if (filter.EntityId is { } entityId)
        {
            query = query.Where(e => e.EntityId == entityId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Operation))
        {
            var operation = filter.Operation.Trim();
            query = query.Where(e => e.Operation == operation);
        }

        if (Enum.TryParse<AuditOutcome>(filter.Outcome, ignoreCase: true, out var outcome))
        {
            query = query.Where(e => e.Outcome == outcome);
        }

        if (filter.CorrelationId is { } correlationId)
        {
            query = query.Where(e => e.CorrelationId == correlationId);
        }

        return query;
    }
}
