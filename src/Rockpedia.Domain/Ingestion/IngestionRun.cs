using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Ingestion;

public enum IngestionRunStatus { Pending, Running, Completed, Failed, Promoted, Cancelled }
public enum IngestionItemStatus { Pending, Promoted, Rejected }
public enum IngestionItemKind { ArtistDetails, Person, Title, Song, LineUp, LineUpMember, Credit, Evidence }

public static class IngestionStorageValues
{
    public static string ToStorageValue(this IngestionRunStatus s) => s switch
    {
        IngestionRunStatus.Pending => "pending", IngestionRunStatus.Running => "running",
        IngestionRunStatus.Completed => "completed", IngestionRunStatus.Failed => "failed",
        IngestionRunStatus.Promoted => "promoted", IngestionRunStatus.Cancelled => "cancelled",
        _ => throw new DomainException($"Unknown ingestion run status '{s}'."),
    };
    public static IngestionRunStatus ParseRunStatus(string v) => v.Trim().ToLowerInvariant() switch
    {
        "pending" => IngestionRunStatus.Pending, "running" => IngestionRunStatus.Running,
        "completed" => IngestionRunStatus.Completed, "failed" => IngestionRunStatus.Failed,
        "promoted" => IngestionRunStatus.Promoted, "cancelled" => IngestionRunStatus.Cancelled,
        _ => throw new DomainException($"Unknown ingestion run status '{v}'."),
    };
    public static string ToStorageValue(this IngestionItemStatus s) => s switch
    {
        IngestionItemStatus.Pending => "pending", IngestionItemStatus.Promoted => "promoted",
        IngestionItemStatus.Rejected => "rejected",
        _ => throw new DomainException($"Unknown ingestion item status '{s}'."),
    };
    public static IngestionItemStatus ParseItemStatus(string v) => v.Trim().ToLowerInvariant() switch
    {
        "pending" => IngestionItemStatus.Pending, "promoted" => IngestionItemStatus.Promoted,
        "rejected" => IngestionItemStatus.Rejected,
        _ => throw new DomainException($"Unknown ingestion item status '{v}'."),
    };
    public static string ToStorageValue(this IngestionItemKind k) => k switch
    {
        IngestionItemKind.ArtistDetails => "artist_details", IngestionItemKind.Person => "person",
        IngestionItemKind.Title => "title", IngestionItemKind.Song => "song",
        IngestionItemKind.LineUp => "line_up", IngestionItemKind.LineUpMember => "line_up_member",
        IngestionItemKind.Credit => "credit", IngestionItemKind.Evidence => "evidence",
        _ => throw new DomainException($"Unknown ingestion item kind '{k}'."),
    };
    public static IngestionItemKind ParseItemKind(string v) => v.Trim().ToLowerInvariant() switch
    {
        "artist_details" => IngestionItemKind.ArtistDetails, "person" => IngestionItemKind.Person,
        "title" => IngestionItemKind.Title, "song" => IngestionItemKind.Song,
        "line_up" => IngestionItemKind.LineUp, "line_up_member" => IngestionItemKind.LineUpMember,
        "credit" => IngestionItemKind.Credit, "evidence" => IngestionItemKind.Evidence,
        _ => throw new DomainException($"Unknown ingestion item kind '{v}'."),
    };
}

/// <summary>One agent execution (owner design 2026-12-13). The agent only
/// proposes; promotion is a separate Admin-approved operation.</summary>
public sealed class IngestionRun
{
    public const int AgentKeyMaxLength = 100;
    public const int TargetNameMaxLength = 500;
    public const int ActorMaxLength = 200;
    public const int ErrorMaxLength = 4000;
    private IngestionRun() { }
    private IngestionRun(string agentKey, int agentVersion, AgentTarget targetType,
        Guid targetId, string targetName, string actor, DateTimeOffset now)
    {
        Id = Guid.CreateVersion7(); AgentKey = agentKey; AgentVersion = agentVersion;
        TargetType = targetType; TargetId = targetId; TargetName = targetName;
        Actor = actor; Status = IngestionRunStatus.Pending; CreatedAt = now; UpdatedAt = now;
    }
    public Guid Id { get; private set; }
    public string AgentKey { get; private set; } = string.Empty;
    public int AgentVersion { get; private set; }
    public AgentTarget TargetType { get; private set; }
    public Guid TargetId { get; private set; }
    public string TargetName { get; private set; } = string.Empty;
    public IngestionRunStatus Status { get; private set; }
    public string Actor { get; private set; } = string.Empty;
    public string? Error { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public static IngestionRun Create(string agentKey, int agentVersion, AgentTarget targetType,
        Guid targetId, string targetName, string actor, DateTimeOffset now)
    {
        if (agentVersion < 1) throw new DomainException("Agent version must be at least 1.");
        return new(Guard.RequiredText(agentKey, "Agent key"), agentVersion, targetType,
            Guard.RequiredId(targetId, "Target id"),
            Truncate(Guard.RequiredText(targetName, "Target name"), TargetNameMaxLength),
            Guard.RequiredText(actor, "Actor"), now);
    }
    public void MarkRunning(DateTimeOffset now)
    {
        if (Status != IngestionRunStatus.Pending) throw new DomainException("Only a pending ingestion run can start.");
        Status = IngestionRunStatus.Running; StartedAt = now; UpdatedAt = now;
    }
    public void MarkCompleted(DateTimeOffset now)
    {
        if (Status != IngestionRunStatus.Running) throw new DomainException("Only a running ingestion run can complete.");
        Status = IngestionRunStatus.Completed; CompletedAt = now; UpdatedAt = now;
    }
    public void MarkFailed(string error, DateTimeOffset now)
    {
        if (Status is IngestionRunStatus.Promoted or IngestionRunStatus.Cancelled)
            throw new DomainException("A finished ingestion run cannot fail.");
        Status = IngestionRunStatus.Failed; Error = Truncate(Guard.RequiredText(error, "Error"), ErrorMaxLength);
        CompletedAt = now; UpdatedAt = now;
    }
    public void MarkPromoted(DateTimeOffset now)
    {
        if (Status is not (IngestionRunStatus.Completed or IngestionRunStatus.Promoted))
            throw new DomainException("Only a completed ingestion run can be promoted.");
        Status = IngestionRunStatus.Promoted; UpdatedAt = now;
    }
    public void MarkCancelled(DateTimeOffset now)
    {
        if (Status is IngestionRunStatus.Promoted or IngestionRunStatus.Failed)
            throw new DomainException("A finished ingestion run cannot be cancelled.");
        Status = IngestionRunStatus.Cancelled; CompletedAt ??= now; UpdatedAt = now;
    }
    private static string Truncate(string v, int max) => v.Length <= max ? v : v[..max];
}

public sealed class IngestionRunEvent
{
    public const int MessageMaxLength = 2000;
    private IngestionRunEvent() { }
    private IngestionRunEvent(Guid runId, int sequence, string message, DateTimeOffset now)
    { Id = Guid.CreateVersion7(); IngestionRunId = runId; Sequence = sequence; Message = message; CreatedAt = now; }
    public Guid Id { get; private set; }
    public Guid IngestionRunId { get; private set; }
    public int Sequence { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public static IngestionRunEvent Create(Guid runId, int sequence, string message, DateTimeOffset now)
    {
        if (sequence < 1) throw new DomainException("Event sequence must be at least 1.");
        var text = Guard.RequiredText(message, "Event message");
        return new(Guard.RequiredId(runId, "Ingestion run id"), sequence,
            text.Length <= MessageMaxLength ? text : text[..MessageMaxLength], now);
    }
}

/// <summary>One reviewable proposal item with a pre-checked checkbox in the
/// popup. Payload is validated JSON; the catalog is written only on Save.</summary>
public sealed class IngestionProposalItem
{
    public const int ClientRefMaxLength = 100;
    public const int SummaryMaxLength = 1000;
    public const int SourceTitleMaxLength = 500;
    public const int SourceUrlMaxLength = 2000;
    public const int ConfidenceMaxLength = 50;
    public const int ConflictMaxLength = 2000;
    private IngestionProposalItem() { }
    private IngestionProposalItem(Guid runId, string clientRef, IngestionItemKind kind,
        string summary, string payloadJson, string? sourceTitle, string? sourceUrl,
        DateOnly? sourceAccessedDate, string? confidence, Guid? duplicateOfId,
        string? conflict, DateTimeOffset now)
    {
        Id = Guid.CreateVersion7(); IngestionRunId = runId; ClientRef = clientRef; Kind = kind;
        Summary = summary; PayloadJson = payloadJson; SourceTitle = sourceTitle; SourceUrl = sourceUrl;
        SourceAccessedDate = sourceAccessedDate; Confidence = confidence; DuplicateOfId = duplicateOfId;
        Conflict = conflict; Status = IngestionItemStatus.Pending; CreatedAt = now; UpdatedAt = now;
    }
    public Guid Id { get; private set; }
    public Guid IngestionRunId { get; private set; }
    public string ClientRef { get; private set; } = string.Empty;
    public IngestionItemKind Kind { get; private set; }
    public string Summary { get; private set; } = string.Empty;
    public string PayloadJson { get; private set; } = string.Empty;
    public string? SourceTitle { get; private set; }
    public string? SourceUrl { get; private set; }
    public DateOnly? SourceAccessedDate { get; private set; }
    public string? Confidence { get; private set; }
    public Guid? DuplicateOfId { get; private set; }
    public string? Conflict { get; private set; }
    public IngestionItemStatus Status { get; private set; }
    public Guid? PromotedEntityId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static IngestionProposalItem Create(Guid runId, string clientRef, IngestionItemKind kind,
        string summary, string payloadJson, string? sourceTitle, string? sourceUrl,
        DateOnly? sourceAccessedDate, string? confidence, Guid? duplicateOfId,
        string? conflict, DateTimeOffset now)
    {
        var reference = Guard.RequiredText(clientRef, "Client reference");
        if (reference.Length > ClientRefMaxLength)
            throw new DomainException($"Client reference must be at most {ClientRefMaxLength} characters.");
        var text = Guard.RequiredText(summary, "Summary");
        return new(Guard.RequiredId(runId, "Ingestion run id"), reference, kind,
            text.Length <= SummaryMaxLength ? text : text[..SummaryMaxLength],
            Guard.RequiredText(payloadJson, "Payload JSON"),
            Optional(sourceTitle, SourceTitleMaxLength), Optional(sourceUrl, SourceUrlMaxLength),
            sourceAccessedDate, Optional(confidence, ConfidenceMaxLength), duplicateOfId,
            Optional(conflict, ConflictMaxLength), now);
    }
    public void MarkPromoted(Guid promotedEntityId, DateTimeOffset now)
    {
        if (Status == IngestionItemStatus.Rejected)
            throw new DomainException("A rejected proposal item cannot be promoted.");
        Status = IngestionItemStatus.Promoted;
        PromotedEntityId = Guard.RequiredId(promotedEntityId, "Promoted entity id");
        UpdatedAt = now;
    }
    public void MarkRejected(DateTimeOffset now)
    {
        if (Status == IngestionItemStatus.Promoted) return;
        Status = IngestionItemStatus.Rejected; UpdatedAt = now;
    }
    private static string? Optional(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var text = value.Trim();
        return text.Length <= max ? text : text[..max];
    }
}
