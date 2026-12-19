using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Rockpedia.Api.Data;
using Rockpedia.Api.Endpoints;
using Rockpedia.Api.Endpoints.Catalog;
using Rockpedia.Application;
using Rockpedia.Application.Dashboard;
using Rockpedia.Application.Ingestion;
using Rockpedia.Application.Common;
using Rockpedia.Api.Security;
using Rockpedia.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var dataProtectionKeysPath = builder.Configuration["DataProtection:KeysPath"];
if (string.IsNullOrWhiteSpace(dataProtectionKeysPath))
{
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException("DataProtection:KeysPath must point to persistent shared storage outside Development.");
    dataProtectionKeysPath = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "data-protection-keys");
}
Directory.CreateDirectory(dataProtectionKeysPath);
builder.Services.AddDataProtection()
    .SetApplicationName("RockPedia")
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));
builder.Services.AddSingleton<ICursorProtector, DataProtectionCursorProtector>();

// Community abuse protection. Until Auth-Gateway supplies a trustworthy
// authenticated subject, these policies partition by the socket peer IP.
// Forwarded headers are accepted only from explicitly trusted proxies.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("community-report-submit", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy("community-report-reconsideration", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 2,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

// Forwarded headers (Q10): trust no proxy by default. KnownProxies and
// KnownNetworks stay empty until the HML/PRD topology defines the
// trusted-proxy CIDRs, so X-Forwarded-For/Proto from untrusted peers are
// ignored and Development behavior is unchanged.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownProxies.Clear();
    options.KnownNetworks.Clear();
});

var connectionString =
    builder.Configuration.GetConnectionString("rockpedia") ??
    builder.Configuration.GetConnectionString("DefaultConnection") ??
    throw new InvalidOperationException(
        "The Rockpedia database connection string was not provided.");

builder.Services.AddDbContext<RockpediaDbContext>(options =>
    options.UseNpgsql(connectionString));

// New catalog (slice 2): application use cases plus persistence on the
// rockpedia-db database. Registered only when its connection string is
// present, so hosts without it keep serving the legacy surface alone.
var catalogConnectionString = builder.Configuration.GetConnectionString("rockpedia-db");
if (!string.IsNullOrWhiteSpace(catalogConnectionString))
{
    builder.Services.AddCatalogApplication();
    builder.Services.AddCatalogPersistence(
        catalogConnectionString,
        string.IsNullOrWhiteSpace(builder.Configuration["Images:StoragePath"])
            ? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "images")
            : builder.Configuration["Images:StoragePath"],
        // Robot-button ingestion LLM: the owner's AI-Gateway, configured
        // outside the repository (user secrets / environment). Missing
        // values fail closed with 503 on the start endpoint.
        new IngestionLlmOptions(
            builder.Configuration["Ingestion:LlmBaseUrl"],
            builder.Configuration["Ingestion:LlmApiKey"],
            builder.Configuration["Ingestion:LlmModel"]));
    // Live dashboard: SignalR hub fed by the catalog unit of work
    // through IDashboardChangeNotifier. Registered after
    // AddCatalogApplication so this broadcaster wins over the default
    // no-op notifier. No CORS policy is needed: the Web client is
    // same-origin and its nginx reverse-proxies /hubs/ to this Api,
    // exactly like /api/. The broadcast payload is only a UTC
    // timestamp; clients refetch the public dashboard aggregation.
    builder.Services.AddSignalR();
    builder.Services.AddSingleton<Rockpedia.Api.DashboardChangeBroadcaster>(provider =>
        new Rockpedia.Api.DashboardChangeBroadcaster(cancellationToken =>
            provider.GetRequiredService<IHubContext<Rockpedia.Api.DashboardHub>>()
                .Clients.All.SendAsync(
                    Rockpedia.Api.DashboardChangeBroadcaster.ChangedEventName,
                    provider.GetRequiredService<TimeProvider>().GetUtcNow(),
                    cancellationToken)));
    builder.Services.AddSingleton<IDashboardChangeNotifier>(provider =>
        provider.GetRequiredService<Rockpedia.Api.DashboardChangeBroadcaster>());
    builder.Services.AddSingleton<Rockpedia.Api.IngestionRunQueue>();
    builder.Services.AddSingleton<IIngestionRunQueue>(provider =>
        provider.GetRequiredService<Rockpedia.Api.IngestionRunQueue>());
    builder.Services.AddHostedService<Rockpedia.Api.IngestionRunWorker>();
}

var app = builder.Build();

// Q10 access log: records API request metadata (never bodies or
// credentials). Runs before forwarded-headers processing so the raw
// X-Forwarded-For is captured uninterpreted, and before the
// fail-closed guard so rejected mutations are logged too; no-ops
// when the catalog is not registered.
if (!string.IsNullOrWhiteSpace(catalogConnectionString))
{
    app.UseMiddleware<Rockpedia.Api.AccessLoggingMiddleware>();
}

app.UseForwardedHeaders();
app.UseRouting();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    // Until Auth-Gateway integration and local authorization are implemented,
    // fail closed for catalog mutations and user-specific data endpoints.
    app.Use(async (context, next) =>
    {
        var path = context.Request.Path;
        var isMutation =
            HttpMethods.IsPost(context.Request.Method) ||
            HttpMethods.IsPut(context.Request.Method) ||
            HttpMethods.IsPatch(context.Request.Method) ||
            HttpMethods.IsDelete(context.Request.Method);

        var isUserDataEndpoint =
            path.StartsWithSegments("/api/ratings") ||
            path.StartsWithSegments("/api/usercollection") ||
            path.StartsWithSegments("/api/community/collection");

        if ((isMutation && path.StartsWithSegments("/api")) || isUserDataEndpoint)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        await next();
    });
}

app.MapHealthEndpoints();
ApiEndpoints.MapEndpoints(app);

if (!string.IsNullOrWhiteSpace(catalogConnectionString))
{
    app.MapCatalogArtistEndpoints();
    app.MapCatalogArtistCatalogEndpoints();
    app.MapCatalogSearchEndpoints();
    app.MapCatalogLineUpEndpoints();
    app.MapCatalogLineUpCatalogEndpoints();
    app.MapCatalogTitleEndpoints();
    app.MapCatalogSongEndpoints();
    app.MapCatalogTitleTypeEndpoints();
    app.MapCatalogPersonEndpoints();
    app.MapCatalogPersonCatalogEndpoints();
    app.MapCatalogRoleEndpoints();
    app.MapCatalogCreditEndpoints();
    app.MapCatalogGenreEndpoints();
    app.MapCatalogReleaseRecordingEndpoints();
    app.MapCommunityEndpoints();
    app.MapCatalogSourceEndpoints();
    app.MapDashboardEndpoints();
    app.MapCatalogImageEndpoints();
    app.MapCatalogMergeEndpoints();
    app.MapAuditAccessEndpoints();
    app.MapCatalogAgentEndpoints();
    app.MapCatalogRankingSettingsEndpoints();
    app.MapCatalogIngestionEndpoints();
    // Anonymous, read-only live-dashboard hub (no client-callable
    // methods). Outside /api, so the access log and the production
    // fail-closed mutation guard do not apply to negotiate/transport.
    app.MapHub<Rockpedia.Api.DashboardHub>("/hubs/dashboard");
}

app.Run();

public partial class Program
{
}
