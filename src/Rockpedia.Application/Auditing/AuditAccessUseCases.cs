using System.Globalization;
using System.Text;
using System.Text.Json;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Auditing;

namespace Rockpedia.Application.Auditing;

/// <summary>
/// Audit explorer and access-log screens (P2-15, owner scope 2026-12-13).
/// Everything here is Admin-only; the API additionally restricts these
/// endpoints to Development until Auth-Gateway authentication lands.
/// Exports and masked-value reveals are themselves audit-logged (Q9).
/// Retention, anonymization and trusted-proxy resolution stay in the
/// final phase.
/// </summary>
public sealed record AuditEventFilter(
    DateTimeOffset? FromUtc = null,
    DateTimeOffset? ToUtc = null,
    string? ActorId = null,
    string? ActorType = null,
    string? EntityType = null,
    Guid? EntityId = null,
    string? Operation = null,
    string? Outcome = null,
    Guid? CorrelationId = null,
    int Page = 1,
    int PageSize = 50);

public sealed record AuditEventResult(
    Guid Id,
    long Sequence,
    DateTimeOffset OccurredAtUtc,
    string ActorType,
    string ActorId,
    Guid CorrelationId,
    string EntityType,
    Guid EntityId,
    string Operation,
    string Outcome,
    string? FailureReason,
    string PreviousHash,
    string RowHash);

public sealed record AuditDiffFieldResult(
    string Field, string? Before, string? After, bool Changed);

public sealed record AuditEventDetailResult(
    AuditEventResult Event,
    string? BeforeJson,
    string? AfterJson,
    IReadOnlyList<AuditDiffFieldResult> Diff);

public sealed record AuditPageResult(
    IReadOnlyList<AuditEventResult> Items, int TotalCount, int Page, int PageSize);

public sealed record AuditIntegrityResult(
    bool IsValid,
    long EventCount,
    long? FirstSequence,
    long? LastSequence,
    string? CheckpointHash,
    long? FirstBrokenSequence,
    string? Problem,
    DateTimeOffset VerifiedAtUtc);

public sealed record AuditExportResult(
    string FileName, string ContentType, string Content, int RowCount, bool Truncated);

public sealed record AccessLogFilter(
    DateTimeOffset? FromUtc = null,
    DateTimeOffset? ToUtc = null,
    string? Method = null,
    string? PathContains = null,
    int? StatusCode = null,
    int Page = 1,
    int PageSize = 50);

public sealed record AccessLogResult(
    Guid Id,
    DateTimeOffset OccurredAtUtc,
    string Method,
    string PathTemplate,
    int StatusCode,
    long DurationMilliseconds,
    string? ActorType,
    string? ActorId,
    string? MaskedIp,
    string? MaskedUserAgent,
    Guid? CorrelationId);

public sealed record AccessLogPageResult(
    IReadOnlyList<AccessLogResult> Items, int TotalCount, int Page, int PageSize);

public sealed record AccessLogRevealResult(
    Guid Id, string? ResolvedIp, string? ForwardedForRaw, string? UserAgent,
    string? Referer);

public sealed record AccessDayResult(DateOnly Day, int Requests, int Errors);

public sealed record AccessPathResult(
    string PathTemplate, int Requests, int Errors, double AverageDurationMilliseconds);

public sealed record AccessStatusResult(int StatusCode, int Requests);

public sealed record AccessStatisticsResult(
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    int TotalRequests,
    int ErrorRequests,
    int ServerErrorRequests,
    double ErrorRatePercent,
    double AverageDurationMilliseconds,
    IReadOnlyList<AccessDayResult> ByDay,
    IReadOnlyList<AccessPathResult> TopPaths,
    IReadOnlyList<AccessStatusResult> ByStatus);

/// <summary>Persistence port for audit/access reads and access appends.
/// Filtering and paging happen in the store; mapping, diffing, masking,
/// statistics and chain verification live in the handlers so they stay
/// unit-testable with a fake store.</summary>
public interface IAuditAccessStore
{
    Task<(IReadOnlyList<AuditEvent> Items, int TotalCount)> QueryAuditEventsAsync(
        AuditEventFilter filter, CancellationToken cancellationToken);

    Task<AuditEvent?> FindAuditEventAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>All events in sequence order, for export (capped by the
    /// caller through <paramref name="limit"/>) and chain verification.</summary>
    Task<IReadOnlyList<AuditEvent>> LoadAuditEventsAsync(
        AuditEventFilter filter, int limit, CancellationToken cancellationToken);

    Task AppendAccessLogAsync(AccessLogEntry entry, CancellationToken cancellationToken);

    Task<(IReadOnlyList<AccessLogEntry> Items, int TotalCount)> QueryAccessLogsAsync(
        AccessLogFilter filter, CancellationToken cancellationToken);

    Task<AccessLogEntry?> FindAccessLogAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<AccessLogEntry>> LoadAccessLogsAsync(
        DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken cancellationToken);
}

public sealed class AuditQueryHandlers(
    IAuditAccessStore store, ICatalogUnitOfWork unitOfWork, TimeProvider timeProvider)
{
    /// <summary>Synchronous export cap; larger exports as background jobs
    /// remain future work (P2-15).</summary>
    public const int MaxExportRows = 10_000;

    public async Task<UseCaseResult<AuditPageResult>> SearchAsync(
        ActorContext actor, AuditEventFilter filter, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            return Forbidden<AuditPageResult>();
        }

        var normalized = Normalize(filter);
        var (items, total) = await store.QueryAuditEventsAsync(normalized, cancellationToken);
        return UseCaseResult<AuditPageResult>.Success(new AuditPageResult(
            items.Select(Map).ToList(), total, normalized.Page, normalized.PageSize));
    }

    public async Task<UseCaseResult<AuditEventDetailResult>> GetDetailAsync(
        ActorContext actor, Guid id, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            return Forbidden<AuditEventDetailResult>();
        }

        var auditEvent = await store.FindAuditEventAsync(id, cancellationToken);
        return auditEvent is null
            ? UseCaseResult<AuditEventDetailResult>.NotFound("Audit event not found.")
            : UseCaseResult<AuditEventDetailResult>.Success(new AuditEventDetailResult(
                Map(auditEvent), auditEvent.BeforeJson, auditEvent.AfterJson,
                Diff(auditEvent.BeforeJson, auditEvent.AfterJson)));
    }

    /// <summary>Per-record history (P2-15 History tab), newest first.</summary>
    public Task<UseCaseResult<AuditPageResult>> GetHistoryAsync(
        ActorContext actor, string entityType, Guid entityId, int page, int pageSize,
        CancellationToken cancellationToken) =>
        SearchAsync(
            actor,
            new AuditEventFilter(
                EntityType: entityType, EntityId: entityId, Page: page, PageSize: pageSize),
            cancellationToken);

    public async Task<UseCaseResult<AuditIntegrityResult>> VerifyIntegrityAsync(
        ActorContext actor, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            return Forbidden<AuditIntegrityResult>();
        }

        var events = await store.LoadAuditEventsAsync(
            new AuditEventFilter(), int.MaxValue, cancellationToken);
        return UseCaseResult<AuditIntegrityResult>.Success(
            VerifyChain(events, timeProvider.GetUtcNow()));
    }

    /// <summary>Filter-bound CSV/JSON export, audit-logged (P2-15).</summary>
    public async Task<UseCaseResult<AuditExportResult>> ExportAsync(
        ActorContext actor, AuditEventFilter filter, string format,
        CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            return Forbidden<AuditExportResult>();
        }

        var normalizedFormat = format.Trim().ToLowerInvariant();
        if (normalizedFormat is not ("csv" or "json"))
        {
            return UseCaseResult<AuditExportResult>.ValidationFailed(
                "Export format must be csv or json.");
        }

        var events = await store.LoadAuditEventsAsync(
            Normalize(filter), MaxExportRows + 1, cancellationToken);
        var truncated = events.Count > MaxExportRows;
        var rows = events.Take(MaxExportRows).ToList();
        var now = timeProvider.GetUtcNow();
        var content = normalizedFormat == "csv" ? ToCsv(rows) : ToJson(rows);

        // The export itself is an audited operation (P2-15). EntityId is a
        // fresh export id; the filter summary rides in AfterJson.
        await unitOfWork.CommitAsync(
            new AuditEntry(
                actor, now, "AuditExport", Guid.CreateVersion7(), "export",
                BeforeJson: null,
                AfterJson: JsonSerializer.Serialize(new
                {
                    format = normalizedFormat,
                    rowCount = rows.Count,
                    truncated,
                    filter = Describe(filter),
                }),
                AuditOutcome.Succeeded, FailureReason: null),
            cancellationToken);

        var stamp = now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        return UseCaseResult<AuditExportResult>.Success(new AuditExportResult(
            $"audit-export-{stamp}.{normalizedFormat}",
            normalizedFormat == "csv" ? "text/csv" : "application/json",
            content, rows.Count, truncated));
    }

    internal static AuditIntegrityResult VerifyChain(
        IReadOnlyList<AuditEvent> events, DateTimeOffset verifiedAtUtc)
    {
        var ordered = events.OrderBy(e => e.Sequence).ToList();
        string? problem = null;
        long? firstBroken = null;
        var expectedPrevious = AuditEvent.GenesisHash;
        long? expectedSequence = null;

        foreach (var auditEvent in ordered)
        {
            if (expectedSequence is { } expected && auditEvent.Sequence != expected)
            {
                problem = $"Sequence gap: expected {expected}, found {auditEvent.Sequence}.";
                firstBroken = auditEvent.Sequence;
                break;
            }

            if (!string.Equals(auditEvent.PreviousHash, expectedPrevious, StringComparison.Ordinal))
            {
                problem = "Previous-hash linkage is broken.";
                firstBroken = auditEvent.Sequence;
                break;
            }

            if (!auditEvent.HasValidRowHash())
            {
                problem = "Row hash does not match the stored fields.";
                firstBroken = auditEvent.Sequence;
                break;
            }

            expectedPrevious = auditEvent.RowHash;
            expectedSequence = auditEvent.Sequence + 1;
        }

        return new AuditIntegrityResult(
            problem is null,
            ordered.Count,
            ordered.FirstOrDefault()?.Sequence,
            ordered.LastOrDefault()?.Sequence,
            ordered.LastOrDefault()?.RowHash,
            firstBroken,
            problem,
            verifiedAtUtc);
    }

    /// <summary>Field-level before/after diff. Payloads were redacted at
    /// write time (Q9); secret-looking keys are masked again here as
    /// defense in depth.</summary>
    internal static IReadOnlyList<AuditDiffFieldResult> Diff(string? beforeJson, string? afterJson)
    {
        var before = ParseObject(beforeJson);
        var after = ParseObject(afterJson);
        return before.Keys.Union(after.Keys)
            .OrderBy(key => key, StringComparer.Ordinal)
            .Select(key =>
            {
                var beforeValue = before.GetValueOrDefault(key);
                var afterValue = after.GetValueOrDefault(key);
                return new AuditDiffFieldResult(
                    key,
                    Mask(key, beforeValue),
                    Mask(key, afterValue),
                    !string.Equals(beforeValue, afterValue, StringComparison.Ordinal));
            })
            .ToList();
    }

    private static Dictionary<string, string?> ParseObject(string? json)
    {
        var result = new Dictionary<string, string?>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(json))
        {
            return result;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                result["value"] = document.RootElement.GetRawText();
                return result;
            }

            foreach (var property in document.RootElement.EnumerateObject())
            {
                result[property.Name] = property.Value.ValueKind == JsonValueKind.Null
                    ? null
                    : property.Value.ValueKind == JsonValueKind.String
                        ? property.Value.GetString()
                        : property.Value.GetRawText();
            }
        }
        catch (JsonException)
        {
            result["value"] = json;
        }

        return result;
    }

    private static string? Mask(string field, string? value)
    {
        if (value is null)
        {
            return null;
        }

        var lower = field.ToLowerInvariant();
        return lower.Contains("password") || lower.Contains("token") ||
               lower.Contains("secret") || lower.Contains("credential")
            ? "[redacted]"
            : value;
    }

    private static string ToCsv(IReadOnlyList<AuditEvent> events)
    {
        var builder = new StringBuilder();
        builder.AppendLine(
            "sequence,occurred_at_utc,actor_type,actor_id,correlation_id,entity_type," +
            "entity_id,operation,outcome,failure_reason,row_hash");
        foreach (var e in events)
        {
            builder.AppendLine(string.Join(",", new[]
            {
                e.Sequence.ToString(CultureInfo.InvariantCulture),
                e.OccurredAtUtc.ToString("O", CultureInfo.InvariantCulture),
                Csv(e.ActorType.ToString()),
                Csv(e.ActorId),
                e.CorrelationId.ToString("D"),
                Csv(e.EntityType),
                e.EntityId.ToString("D"),
                Csv(e.Operation),
                Csv(e.Outcome.ToString()),
                Csv(e.FailureReason),
                e.RowHash,
            }));
        }

        return builder.ToString();
    }

    private static string Csv(string? value) =>
        value is null ? string.Empty
        : value.Contains(',') || value.Contains('"') || value.Contains('\n')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;

    private static string ToJson(IReadOnlyList<AuditEvent> events) =>
        JsonSerializer.Serialize(
            events.Select(e => new
            {
                e.Id,
                e.Sequence,
                e.OccurredAtUtc,
                ActorType = e.ActorType.ToString(),
                e.ActorId,
                e.CorrelationId,
                e.EntityType,
                e.EntityId,
                e.Operation,
                e.BeforeJson,
                e.AfterJson,
                Outcome = e.Outcome.ToString(),
                e.FailureReason,
                e.PreviousHash,
                e.RowHash,
            }),
            new JsonSerializerOptions { WriteIndented = true });

    private static string Describe(AuditEventFilter filter) => string.Join(
        ";",
        new[]
        {
            filter.FromUtc is { } from ? $"from={from:O}" : null,
            filter.ToUtc is { } to ? $"to={to:O}" : null,
            filter.ActorId is { } actor ? $"actor={actor}" : null,
            filter.EntityType is { } entity ? $"entity={entity}" : null,
            filter.EntityId is { } entityId ? $"entityId={entityId:D}" : null,
            filter.Operation is { } operation ? $"operation={operation}" : null,
            filter.Outcome is { } outcome ? $"outcome={outcome}" : null,
            filter.CorrelationId is { } correlation ? $"correlation={correlation:D}" : null,
        }.Where(part => part is not null));

    internal static AuditEventResult Map(AuditEvent e) => new(
        e.Id, e.Sequence, e.OccurredAtUtc, e.ActorType.ToString(), e.ActorId,
        e.CorrelationId, e.EntityType, e.EntityId, e.Operation,
        e.Outcome.ToString(), e.FailureReason, e.PreviousHash, e.RowHash);

    private static AuditEventFilter Normalize(AuditEventFilter filter) => filter with
    {
        Page = Math.Max(1, filter.Page),
        PageSize = Math.Clamp(filter.PageSize, 1, 200),
    };

    private static UseCaseResult<T> Forbidden<T>() =>
        UseCaseResult<T>.Forbidden("Audit and access logs are Admin-only.");
}

public sealed class AccessQueryHandlers(
    IAuditAccessStore store, ICatalogUnitOfWork unitOfWork, TimeProvider timeProvider)
{
    public async Task<UseCaseResult<AccessLogPageResult>> SearchAsync(
        ActorContext actor, AccessLogFilter filter, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            return UseCaseResult<AccessLogPageResult>.Forbidden(
                "Audit and access logs are Admin-only.");
        }

        var normalized = filter with
        {
            Page = Math.Max(1, filter.Page),
            PageSize = Math.Clamp(filter.PageSize, 1, 200),
        };
        var (items, total) = await store.QueryAccessLogsAsync(normalized, cancellationToken);
        return UseCaseResult<AccessLogPageResult>.Success(new AccessLogPageResult(
            items.Select(MapMasked).ToList(), total, normalized.Page, normalized.PageSize));
    }

    /// <summary>Per-row reveal of masked IP/User-Agent, audit-logged (P2-15).</summary>
    public async Task<UseCaseResult<AccessLogRevealResult>> RevealAsync(
        ActorContext actor, Guid id, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            return UseCaseResult<AccessLogRevealResult>.Forbidden(
                "Audit and access logs are Admin-only.");
        }

        var entry = await store.FindAccessLogAsync(id, cancellationToken);
        if (entry is null)
        {
            return UseCaseResult<AccessLogRevealResult>.NotFound("Access log row not found.");
        }

        await unitOfWork.CommitAsync(
            new AuditEntry(
                actor, timeProvider.GetUtcNow(), "AccessLog", entry.Id, "reveal",
                BeforeJson: null,
                AfterJson: JsonSerializer.Serialize(new
                {
                    entry.Method,
                    entry.PathTemplate,
                    entry.StatusCode,
                }),
                AuditOutcome.Succeeded, FailureReason: null),
            cancellationToken);

        return UseCaseResult<AccessLogRevealResult>.Success(new AccessLogRevealResult(
            entry.Id, entry.ResolvedIp, entry.ForwardedForRaw, entry.UserAgent,
            entry.Referer));
    }

    public async Task<UseCaseResult<AccessStatisticsResult>> StatisticsAsync(
        ActorContext actor, DateTimeOffset? fromUtc, DateTimeOffset? toUtc,
        CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            return UseCaseResult<AccessStatisticsResult>.Forbidden(
                "Audit and access logs are Admin-only.");
        }

        var to = (toUtc ?? timeProvider.GetUtcNow()).ToUniversalTime();
        var from = (fromUtc ?? to.AddDays(-30)).ToUniversalTime();
        if (from > to)
        {
            return UseCaseResult<AccessStatisticsResult>.ValidationFailed(
                "The statistics period start must not be after its end.");
        }

        var rows = await store.LoadAccessLogsAsync(from, to, cancellationToken);
        return UseCaseResult<AccessStatisticsResult>.Success(Aggregate(rows, from, to));
    }

    internal static AccessStatisticsResult Aggregate(
        IReadOnlyList<AccessLogEntry> rows, DateTimeOffset from, DateTimeOffset to)
    {
        var errors = rows.Count(r => r.StatusCode >= 400);
        return new AccessStatisticsResult(
            from,
            to,
            rows.Count,
            errors,
            rows.Count(r => r.StatusCode >= 500),
            rows.Count == 0 ? 0 : Math.Round(100.0 * errors / rows.Count, 2),
            rows.Count == 0 ? 0 : Math.Round(rows.Average(r => r.DurationMilliseconds), 1),
            rows.GroupBy(r => DateOnly.FromDateTime(r.OccurredAtUtc.UtcDateTime))
                .OrderBy(group => group.Key)
                .Select(group => new AccessDayResult(
                    group.Key, group.Count(), group.Count(r => r.StatusCode >= 400)))
                .ToList(),
            rows.GroupBy(r => r.PathTemplate)
                .Select(group => new AccessPathResult(
                    group.Key,
                    group.Count(),
                    group.Count(r => r.StatusCode >= 400),
                    Math.Round(group.Average(r => r.DurationMilliseconds), 1)))
                .OrderByDescending(path => path.Requests)
                .ThenBy(path => path.PathTemplate, StringComparer.Ordinal)
                .Take(25)
                .ToList(),
            rows.GroupBy(r => r.StatusCode)
                .OrderBy(group => group.Key)
                .Select(group => new AccessStatusResult(group.Key, group.Count()))
                .ToList());
    }

    internal static AccessLogResult MapMasked(AccessLogEntry e) => new(
        e.Id, e.OccurredAtUtc, e.Method, e.PathTemplate, e.StatusCode,
        e.DurationMilliseconds, e.ActorType, e.ActorId,
        MaskIp(e.ResolvedIp), MaskUserAgent(e.UserAgent), e.CorrelationId);

    /// <summary>IPv4 keeps two octets, IPv6 keeps two groups; anything
    /// else is fully masked. Full values need the audit-logged reveal.</summary>
    internal static string? MaskIp(string? ip)
    {
        if (string.IsNullOrWhiteSpace(ip))
        {
            return null;
        }

        var trimmed = ip.Trim();
        if (trimmed.Contains(':'))
        {
            var groups = trimmed.Split(':');
            return groups.Length >= 2 ? $"{groups[0]}:{groups[1]}:…" : "…";
        }

        var octets = trimmed.Split('.');
        return octets.Length == 4 ? $"{octets[0]}.{octets[1]}.*.*" : "…";
    }

    internal static string? MaskUserAgent(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
        {
            return null;
        }

        var trimmed = userAgent.Trim();
        return trimmed.Length <= 24 ? trimmed : trimmed[..24] + "…";
    }
}
