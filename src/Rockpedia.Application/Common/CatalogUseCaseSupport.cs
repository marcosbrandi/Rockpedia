using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.Common;

/// <summary>Partial-date input in stored form (Q6): YYYY[-MM[-DD]] plus precision.</summary>
public sealed record PartialDateInput(string Value, string? Precision = null)
{
    public PartialDate ToPartialDate() => PartialDate.Parse(Value, Precision);
}

public sealed record PartialDateResult(string Value, string Precision)
{
    public static PartialDateResult? From(PartialDate? date) =>
        date is null ? null : new PartialDateResult(date.Value, date.PrecisionStorageValue);
}

/// <summary>
/// Shared command plumbing replicated from the Artist reference slice:
/// Admin enforcement, audited commit with typed conflicts, and
/// best-effort failed-attempt auditing.
/// </summary>
internal static class CatalogUseCaseSupport
{
    public static async Task<UseCaseResult<TResult>> CommitAsync<TResult>(
        ICatalogUnitOfWork unitOfWork,
        ActorContext actor,
        DateTimeOffset now,
        string entityType,
        Guid entityId,
        string operation,
        string? beforeJson,
        string afterJson,
        Func<TResult> resultFactory,
        CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.CommitAsync(
                new AuditEntry(
                    actor, now, entityType, entityId, operation,
                    beforeJson, afterJson, AuditOutcome.Succeeded, FailureReason: null),
                cancellationToken);
        }
        catch (ConcurrencyConflictException exception)
        {
            return UseCaseResult<TResult>.Conflict(exception.Message);
        }
        catch (CatalogConflictException exception)
        {
            return UseCaseResult<TResult>.Conflict(exception.Message);
        }

        return UseCaseResult<TResult>.Success(resultFactory());
    }

    public static async Task RecordFailureAsync(
        ICatalogUnitOfWork unitOfWork,
        ActorContext actor,
        DateTimeOffset now,
        string entityType,
        Guid entityId,
        string operation,
        string failureReason,
        CancellationToken cancellationToken)
    {
        if (entityId == Guid.Empty ||
            actor.CorrelationId == Guid.Empty ||
            string.IsNullOrWhiteSpace(actor.ActorId))
        {
            return;
        }

        try
        {
            await unitOfWork.RecordFailedAttemptAsync(
                new AuditEntry(
                    actor, now, entityType, entityId, operation,
                    BeforeJson: null, AfterJson: null, AuditOutcome.Failed, failureReason),
                cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Best effort: never mask the original use-case outcome.
        }
    }

    /// <summary>
    /// Follows a merged record's redirect chain (P1-C) to the final
    /// survivor. Returns null when the chain is broken or cyclic; the
    /// caller then answers not-found, so a merged id never leaks more
    /// than the survivor's own visibility allows (P2-18).
    /// </summary>
    public static async Task<(Guid SurvivorId, TEntity Survivor)?>
        ResolveMergeRedirectAsync<TEntity>(
            TEntity merged,
            Func<TEntity, Guid?> mergedIntoOf,
            Func<Guid, Task<TEntity?>> findById,
            CancellationToken cancellationToken)
        where TEntity : CatalogEntity
    {
        var seen = new HashSet<Guid> { merged.Id };
        var nextId = mergedIntoOf(merged);
        while (nextId is not null)
        {
            if (!seen.Add(nextId.Value))
            {
                return null;
            }

            var next = await findById(nextId.Value);
            if (next is null)
            {
                return null;
            }

            if (mergedIntoOf(next) is null)
            {
                return (next.Id, next);
            }

            nextId = mergedIntoOf(next);
        }

        return null;
    }

    public static bool IsValidPage(int page, int pageSize) =>
        page >= 1 && pageSize is >= 1 and <= 100;
}
