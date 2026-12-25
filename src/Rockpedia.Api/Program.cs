using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Rockpedia.Api.Data;
using Rockpedia.Api.Endpoints;
using Rockpedia.Api.Endpoints.Catalog;
using Rockpedia.Application;
using Rockpedia.Application.Dashboard;
using Rockpedia.Application.Ingestion;
using Rockpedia.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);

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
var dashboardListenerEnabled =
    !string.IsNullOrWhiteSpace(catalogConnectionString) &&
    builder.Configuration.GetValue("DashboardEvents:PostgresListenerEnabled", true);
builder.Services.AddSingleton(new Rockpedia.Api.DashboardPostgresListenerHealth(dashboardListenerEnabled));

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
    // Live dashboard: SSE is the primary server-to-browser invalidation
    // transport; the existing SignalR hub remains available during
    // comparison as a rollback path.
    builder.Services.AddSignalR();
    builder.Services.AddSingleton<Rockpedia.Api.DashboardEventStream>();
    builder.Services.AddSingleton<Rockpedia.Api.DashboardChangeBroadcaster>(provider =>
        new Rockpedia.Api.DashboardChangeBroadcaster(async cancellationToken =>
        {
            var occurredAt = provider.GetRequiredService<TimeProvider>().GetUtcNow();
            provider.GetRequiredService<Rockpedia.Api.DashboardEventStream>()
                .Publish(occurredAt);
            await provider.GetRequiredService<IHubContext<Rockpedia.Api.DashboardHub>>()
                .Clients.All.SendAsync(
                    Rockpedia.Api.DashboardChangeBroadcaster.ChangedEventName,
                    occurredAt,
                    cancellationToken);
        }));
    builder.Services.AddSingleton<IDashboardChangeNotifier>(provider =>
        provider.GetRequiredService<Rockpedia.Api.DashboardChangeBroadcaster>());

    if (dashboardListenerEnabled)
        builder.Services.AddHostedService(provider => new Rockpedia.Api.DashboardPostgresListener(
            catalogConnectionString,
            provider.GetRequiredService<IDashboardChangeNotifier>(),
            provider.GetRequiredService<ILogger<Rockpedia.Api.DashboardPostgresListener>>(),
            provider.GetRequiredService<Rockpedia.Api.DashboardPostgresListenerHealth>(),
            provider.GetRequiredService<TimeProvider>()));

    if (builder.Configuration.GetValue("DashboardEvents:OutboxCleanupEnabled", true))
    {
        var retentionDays = Math.Clamp(builder.Configuration.GetValue("DashboardEvents:OutboxRetentionDays", 30), 1, 3650);
        var intervalMinutes = Math.Clamp(builder.Configuration.GetValue("DashboardEvents:OutboxCleanupIntervalMinutes", 360), 5, 1440);
        var batchSize = Math.Clamp(builder.Configuration.GetValue("DashboardEvents:OutboxCleanupBatchSize", 1000), 100, 10000);
        var maxBatches = Math.Clamp(builder.Configuration.GetValue("DashboardEvents:OutboxCleanupMaxBatchesPerRun", 10), 1, 100);
        builder.Services.AddHostedService(provider => new Rockpedia.Api.DashboardOutboxMaintenanceService(
            catalogConnectionString,
            new Rockpedia.Api.DashboardOutboxMaintenanceOptions(
                retentionDays, intervalMinutes, batchSize, maxBatches),
            provider.GetRequiredService<ILogger<Rockpedia.Api.DashboardOutboxMaintenanceService>>(),
            provider.GetRequiredService<TimeProvider>()));
    }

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
    app.MapCatalogReferenceEndpoints();
    app.MapDashboardEndpoints();
    app.MapDashboardEventEndpoints();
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
