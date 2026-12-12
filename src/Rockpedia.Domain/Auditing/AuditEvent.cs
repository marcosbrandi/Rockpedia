using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Auditing;

/// <summary>Who performed an audited operation (owner decision Q9).</summary>
public enum AuditActorType
{
    HumanUser,
    Admin,
    Agent,
    Integration,
    AutomatedProcess,
}

/// <summary>Outcome of an audited operation (owner decision Q9).</summary>
public enum AuditOutcome
{
    Succeeded,
    Failed,
    RolledBack,
}

/// <summary>
/// One append-only audit event (Q9). Instances are immutable: there is no
/// update or delete operation. Each row carries a monotonic sequence and a
/// SHA-256 hash chaining the previous row's hash, so tampering with stored
/// history is detectable. Redaction of sensitive values happens before an
/// event is created; secrets are never stored in any form.
/// </summary>
public sealed class AuditEvent
{
    /// <summary>Hash algorithm version of the canonical payload format below.</summary>
    public const int CurrentHashAlgorithmVersion = 1;

    /// <summary>Fixed previous-hash value the first row chains from.</summary>
    public static string GenesisHash { get; } = new('0', 64);

    private AuditEvent()
    {
    }

    private AuditEvent(
        long sequence,
        DateTimeOffset occurredAtUtc,
        AuditActorType actorType,
        string actorId,
        Guid correlationId,
        string entityType,
        Guid entityId,
        string operation,
        string? beforeJson,
        string? afterJson,
        AuditOutcome outcome,
        string? failureReason,
        string previousHash)
    {
        Id = Guid.CreateVersion7();
        Sequence = sequence;
        OccurredAtUtc = occurredAtUtc;
        ActorType = actorType;
        ActorId = actorId;
        CorrelationId = correlationId;
        EntityType = entityType;
        EntityId = entityId;
        Operation = operation;
        BeforeJson = beforeJson;
        AfterJson = afterJson;
        Outcome = outcome;
        FailureReason = failureReason;
        HashAlgorithmVersion = CurrentHashAlgorithmVersion;
        PreviousHash = previousHash;
        RowHash = ComputeRowHash(
            previousHash,
            CanonicalPayload(
                sequence,
                occurredAtUtc,
                actorType,
                actorId,
                correlationId,
                entityType,
                entityId,
                operation,
                beforeJson,
                afterJson,
                outcome,
                failureReason));
    }

    public Guid Id { get; private set; }

    /// <summary>Monotonic sequence defining chain order, separate from the UUIDv7 id.</summary>
    public long Sequence { get; private set; }

    public DateTimeOffset OccurredAtUtc { get; private set; }

    public AuditActorType ActorType { get; private set; }

    public string ActorId { get; private set; } = string.Empty;

    public Guid CorrelationId { get; private set; }

    public string EntityType { get; private set; } = string.Empty;

    public Guid EntityId { get; private set; }

    public string Operation { get; private set; } = string.Empty;

    public string? BeforeJson { get; private set; }

    public string? AfterJson { get; private set; }

    public AuditOutcome Outcome { get; private set; }

    public string? FailureReason { get; private set; }

    public int HashAlgorithmVersion { get; private set; }

    public string PreviousHash { get; private set; } = string.Empty;

    public string RowHash { get; private set; } = string.Empty;

    public static AuditEvent Create(
        long sequence,
        DateTimeOffset occurredAtUtc,
        AuditActorType actorType,
        string actorId,
        Guid correlationId,
        string entityType,
        Guid entityId,
        string operation,
        string? beforeJson,
        string? afterJson,
        AuditOutcome outcome,
        string? failureReason,
        string previousHash)
    {
        if (sequence <= 0)
        {
            throw new DomainException("Audit sequence must be greater than zero.");
        }

        if (outcome != AuditOutcome.Succeeded && string.IsNullOrWhiteSpace(failureReason))
        {
            throw new DomainException("A failed or rolled-back audit event requires a failure reason.");
        }

        return new AuditEvent(
            sequence,
            occurredAtUtc.ToUniversalTime(),
            actorType,
            Guard.RequiredText(actorId, "Audit actor id"),
            Guard.RequiredId(correlationId, "Audit correlation id"),
            Guard.RequiredText(entityType, "Audit entity type"),
            Guard.RequiredId(entityId, "Audit entity id"),
            Guard.RequiredText(operation, "Audit operation"),
            beforeJson,
            afterJson,
            outcome,
            string.IsNullOrWhiteSpace(failureReason) ? null : failureReason.Trim(),
            Guard.RequiredText(previousHash, "Audit previous hash"));
    }

    /// <summary>Recomputes this row's hash from its stored fields.</summary>
    public bool HasValidRowHash() =>
        string.Equals(
            RowHash,
            ComputeRowHash(
                PreviousHash,
                CanonicalPayload(
                    Sequence,
                    OccurredAtUtc,
                    ActorType,
                    ActorId,
                    CorrelationId,
                    EntityType,
                    EntityId,
                    Operation,
                    BeforeJson,
                    AfterJson,
                    Outcome,
                    FailureReason)),
            StringComparison.Ordinal);

    private static string CanonicalPayload(
        long sequence,
        DateTimeOffset occurredAtUtc,
        AuditActorType actorType,
        string actorId,
        Guid correlationId,
        string entityType,
        Guid entityId,
        string operation,
        string? beforeJson,
        string? afterJson,
        AuditOutcome outcome,
        string? failureReason) =>
        string.Join(
            '\n',
            CurrentHashAlgorithmVersion.ToString(CultureInfo.InvariantCulture),
            sequence.ToString(CultureInfo.InvariantCulture),
            occurredAtUtc.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
            actorType.ToString(),
            actorId,
            correlationId.ToString("D"),
            entityType,
            entityId.ToString("D"),
            operation,
            beforeJson ?? string.Empty,
            afterJson ?? string.Empty,
            outcome.ToString(),
            failureReason ?? string.Empty);

    private static string ComputeRowHash(string previousHash, string canonicalPayload)
    {
        var bytes = Encoding.UTF8.GetBytes(previousHash + canonicalPayload);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }
}
