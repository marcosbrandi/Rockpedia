using System.Text.Json;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Auditing;

namespace Rockpedia.Application.Merge;

/// <summary>
/// Admin-only record merge (P1-C). Preview and execution build the same
/// plan; execution applies it and commits with one Q9 audit event carrying
/// the full merge summary, in the same transaction as every repoint and
/// deduplication.
/// </summary>
public sealed class MergeCommandHandlers(
    IMergeStore store,
    ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<UseCaseResult<MergePreviewResult>> HandleAsync(
        PreviewMergeCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<MergePreviewResult>.Forbidden(
                "Only an Admin can preview a record merge.");
        }

        var workspace = await store.LoadWorkspaceAsync(cancellationToken);
        var plan = MergePlanner.TryPlan(
            workspace, command.EntityType, command.SurvivorId, command.LoserId,
            out var error);
        if (plan is null)
        {
            return Error<MergePreviewResult>(error!);
        }

        return UseCaseResult<MergePreviewResult>.Success(new MergePreviewResult(
            plan.EntityType,
            plan.SurvivorId,
            plan.SurvivorName,
            plan.SurvivorStatus,
            plan.LoserId,
            plan.LoserName,
            plan.LoserStatus,
            plan.Blockers.Count == 0,
            plan.Relations,
            plan.Conflicts,
            plan.Blockers));
    }

    public async Task<UseCaseResult<MergeResult>> HandleAsync(
        ExecuteMergeCommand command, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<MergeResult>.Forbidden(
                "Only an Admin can merge records.");
        }

        var workspace = await store.LoadWorkspaceAsync(cancellationToken);
        var plan = MergePlanner.TryPlan(
            workspace, command.EntityType, command.SurvivorId, command.LoserId,
            out var error);
        if (plan is null)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, command.Actor, now, EntityTypeName(command.EntityType),
                command.LoserId, "merge", error!, cancellationToken);
            return Error<MergeResult>(error!);
        }

        if (plan.Blockers.Count > 0)
        {
            var reason = string.Join(" ", plan.Blockers);
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, command.Actor, now, EntityTypeName(plan.EntityType),
                plan.LoserId, "merge", reason, cancellationToken);
            return UseCaseResult<MergeResult>.Conflict(reason);
        }

        foreach (var action in plan.Actions)
        {
            action(now);
        }

        var summary = JsonSerializer.Serialize(new
        {
            entityType = plan.EntityType,
            survivorId = plan.SurvivorId,
            survivorName = plan.SurvivorName,
            survivorStatus = plan.SurvivorStatus,
            loserId = plan.LoserId,
            loserName = plan.LoserName,
            loserStatus = plan.LoserStatus,
            relations = plan.Relations.Select(relation => new
            {
                relation = relation.Relation,
                repointed = relation.Repointed,
                deduplicated = relation.Deduplicated,
            }),
            conflicts = plan.Conflicts,
            mergedAt = now,
        });

        try
        {
            await unitOfWork.CommitAsync(
                new AuditEntry(
                    command.Actor, now, EntityTypeName(plan.EntityType),
                    plan.SurvivorId, "merge",
                    BeforeJson: null, summary, AuditOutcome.Succeeded,
                    FailureReason: null),
                cancellationToken);
        }
        catch (ConcurrencyConflictException exception)
        {
            return UseCaseResult<MergeResult>.Conflict(exception.Message);
        }
        catch (CatalogConflictException exception)
        {
            return UseCaseResult<MergeResult>.Conflict(exception.Message);
        }

        return UseCaseResult<MergeResult>.Success(new MergeResult(
            plan.EntityType,
            plan.SurvivorId,
            plan.SurvivorName,
            plan.LoserId,
            plan.LoserName,
            plan.Relations,
            plan.Conflicts,
            now));
    }

    private static UseCaseResult<T> Error<T>(string error) =>
        error.Contains("not found", StringComparison.OrdinalIgnoreCase)
            ? UseCaseResult<T>.NotFound(error)
            : UseCaseResult<T>.ValidationFailed(error);

    private static string EntityTypeName(string entityType) =>
        entityType.Trim().ToLowerInvariant() switch
        {
            "artist" => "Artist",
            "person" => "Person",
            "title" => "Title",
            "song" => "Song",
            _ => "CatalogRecord",
        };
}
