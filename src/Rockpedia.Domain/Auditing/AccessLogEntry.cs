using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Auditing;

/// <summary>
/// One append-only access-log row (Q10). Records that a request happened,
/// never what it carried: no bodies, credentials, tokens or query strings
/// are stored. The resolved IP and the raw forwarding header are kept
/// separate; trusted-proxy resolution, retention and anonymization are
/// final-phase work, so until then the resolved IP is the TCP peer and
/// the raw header is stored uninterpreted.
/// </summary>
public sealed class AccessLogEntry
{
    private AccessLogEntry()
    {
    }

    private AccessLogEntry(
        DateTimeOffset occurredAtUtc,
        string method,
        string pathTemplate,
        int statusCode,
        long durationMilliseconds,
        string? actorType,
        string? actorId,
        string? resolvedIp,
        string? forwardedForRaw,
        string? userAgent,
        string? referer,
        Guid? correlationId)
    {
        Id = Guid.CreateVersion7();
        OccurredAtUtc = occurredAtUtc;
        Method = method;
        PathTemplate = pathTemplate;
        StatusCode = statusCode;
        DurationMilliseconds = durationMilliseconds;
        ActorType = actorType;
        ActorId = actorId;
        ResolvedIp = resolvedIp;
        ForwardedForRaw = forwardedForRaw;
        UserAgent = userAgent;
        Referer = referer;
        CorrelationId = correlationId;
    }

    public Guid Id { get; private set; }

    public DateTimeOffset OccurredAtUtc { get; private set; }

    public string Method { get; private set; } = string.Empty;

    /// <summary>Route template (for example
    /// <c>/api/catalog/artists/{id:guid}</c>), never the raw path with
    /// identifiers or query string.</summary>
    public string PathTemplate { get; private set; } = string.Empty;

    public int StatusCode { get; private set; }

    public long DurationMilliseconds { get; private set; }

    /// <summary>Null while the caller is anonymous/unknown (pre-auth).</summary>
    public string? ActorType { get; private set; }

    public string? ActorId { get; private set; }

    public string? ResolvedIp { get; private set; }

    /// <summary>Raw <c>X-Forwarded-For</c> header, stored separately and
    /// never trusted for resolution until trusted proxies are configured.</summary>
    public string? ForwardedForRaw { get; private set; }

    public string? UserAgent { get; private set; }

    public string? Referer { get; private set; }

    public Guid? CorrelationId { get; private set; }

    public static AccessLogEntry Create(
        DateTimeOffset occurredAtUtc,
        string method,
        string pathTemplate,
        int statusCode,
        long durationMilliseconds,
        string? actorType = null,
        string? actorId = null,
        string? resolvedIp = null,
        string? forwardedForRaw = null,
        string? userAgent = null,
        string? referer = null,
        Guid? correlationId = null)
    {
        if (statusCode is < 100 or > 599)
        {
            throw new DomainException("Access log status code must be an HTTP status code.");
        }

        if (durationMilliseconds < 0)
        {
            throw new DomainException("Access log duration cannot be negative.");
        }

        return new AccessLogEntry(
            occurredAtUtc.ToUniversalTime(),
            Guard.RequiredText(method, "Access log method").ToUpperInvariant(),
            Guard.RequiredText(pathTemplate, "Access log path template"),
            statusCode,
            durationMilliseconds,
            Trimmed(actorType),
            Trimmed(actorId),
            Trimmed(resolvedIp),
            Trimmed(forwardedForRaw),
            Trimmed(userAgent),
            Trimmed(referer),
            correlationId == Guid.Empty ? null : correlationId);
    }

    private static string? Trimmed(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
