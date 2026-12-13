using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Routing;
using Rockpedia.Application.Auditing;
using Rockpedia.Domain.Auditing;

namespace Rockpedia.Api;

/// <summary>
/// Q10 access logging: one append-only row per API request (health and
/// non-API paths excluded). Only request metadata is stored — method,
/// route template, status, duration, actor when known, resolved IP (TCP
/// peer until trusted proxies are configured), raw forwarding header,
/// User-Agent and Referer. Bodies, credentials and query strings are
/// never logged. A logging failure never breaks the request.
/// </summary>
public sealed partial class AccessLoggingMiddleware(
    RequestDelegate next, IHostEnvironment environment, TimeProvider timeProvider)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path;
        if (!path.StartsWithSegments("/api"))
        {
            await next(context);
            return;
        }

        // Capture before downstream forwarded-headers processing
        // consumes the raw header.
        var forwardedForRaw = Header(context, "X-Forwarded-For");
        var stopwatch = Stopwatch.StartNew();
        await next(context);
        stopwatch.Stop();

        try
        {
            var store = context.RequestServices.GetService<IAuditAccessStore>();
            if (store is null)
            {
                return;
            }

            var isMutation =
                HttpMethods.IsPost(context.Request.Method) ||
                HttpMethods.IsPut(context.Request.Method) ||
                HttpMethods.IsPatch(context.Request.Method) ||
                HttpMethods.IsDelete(context.Request.Method);
            // Pre-auth actor knowledge: Development mutations run as the
            // development Admin; everything else is anonymous for now.
            var developmentAdmin = environment.IsDevelopment() && isMutation;

            await store.AppendAccessLogAsync(
                AccessLogEntry.Create(
                    timeProvider.GetUtcNow(),
                    context.Request.Method,
                    PathTemplate(context),
                    context.Response.StatusCode,
                    stopwatch.ElapsedMilliseconds,
                    actorType: developmentAdmin ? "admin" : null,
                    actorId: developmentAdmin ? "development-admin" : null,
                    resolvedIp: context.Connection.RemoteIpAddress?.ToString(),
                    forwardedForRaw: forwardedForRaw,
                    userAgent: Header(context, "User-Agent"),
                    referer: Header(context, "Referer"),
                    correlationId: CorrelationId(context)),
                context.RequestAborted);
        }
        catch (Exception) when (!context.RequestAborted.IsCancellationRequested)
        {
            // Access logging must never fail the request it describes
            // (for example before the migration has run).
        }
    }

    private static string PathTemplate(HttpContext context)
    {
        var endpoint = context.GetEndpoint() as RouteEndpoint;
        var template = endpoint?.RoutePattern.RawText;
        if (!string.IsNullOrWhiteSpace(template))
        {
            var normalized = template.StartsWith('/') ? template : "/" + template;
            return normalized.Length > 1 ? normalized.TrimEnd('/') : normalized;
        }

        // Unmatched route: normalize identifier-looking segments so raw
        // ids never land in the log.
        return IdentifierSegment().Replace(
            context.Request.Path.Value ?? "/api", "/{id}");
    }

    private static string? Header(HttpContext context, string name)
    {
        var value = context.Request.Headers[name].FirstOrDefault();
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Length <= 1024 ? value : value[..1024];
    }

    private static Guid? CorrelationId(HttpContext context)
    {
        var header = context.Request.Headers["X-Correlation-Id"].FirstOrDefault();
        return Guid.TryParse(header, out var correlationId) &&
               correlationId != Guid.Empty
            ? correlationId
            : null;
    }

    [GeneratedRegex(
        @"/([0-9a-fA-F]{8}-[0-9a-fA-F-]{27,}|\d+)(?=/|$)",
        RegexOptions.Compiled)]
    private static partial Regex IdentifierSegment();
}
