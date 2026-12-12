using Rockpedia.Domain.Auditing;

namespace Rockpedia.Application.Common;

/// <summary>
/// One audit event to append in the same transaction as the mutation it
/// describes (Q9). Sequence allocation and hash chaining are persistence
/// concerns handled by the unit of work.
/// </summary>
public sealed record AuditEntry(
    ActorContext Actor,
    DateTimeOffset OccurredAtUtc,
    string EntityType,
    Guid EntityId,
    string Operation,
    string? BeforeJson,
    string? AfterJson,
    AuditOutcome Outcome,
    string? FailureReason);
