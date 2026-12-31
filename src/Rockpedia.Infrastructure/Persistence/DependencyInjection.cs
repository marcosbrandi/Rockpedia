using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rockpedia.Application.Agents;
using Rockpedia.Application.Artists;
using Rockpedia.Application.ArtistCatalog;
using Rockpedia.Application.Auditing;
using Rockpedia.Application.Community;
using Rockpedia.Application.Credits;
using Rockpedia.Application.Dashboard;
using Rockpedia.Application.Genres;
using Rockpedia.Application.Images;
using Rockpedia.Application.Ingestion;
using Rockpedia.Application.LineUps;
using Rockpedia.Application.LineUpCatalog;
using Rockpedia.Application.Merge;
using Rockpedia.Application.Persons;
using Rockpedia.Application.PersonCatalog;
using Rockpedia.Application.Releases;
using Rockpedia.Application.Roles;
using Rockpedia.Application.Sources;
using Rockpedia.Application.SongCatalog;
using Rockpedia.Application.Songs;
using Rockpedia.Application.TitleCatalog;
using Rockpedia.Application.Titles;
using Rockpedia.Application.TitleSongs;
using Rockpedia.Application.TitleTypes;
using Rockpedia.Application.Common;
using Rockpedia.Application.CatalogSearch;
using Rockpedia.Application.CatalogReferences;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Ingestion;
using Rockpedia.Infrastructure.Storage;

namespace Rockpedia.Infrastructure.Persistence;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the catalog persistence against the <c>rockpedia-db</c>
    /// database connection string supplied by the host. Migrations and
    /// their history table live in that database, separate from the legacy
    /// Api context on the existing <c>rockpedia</c> database.
    /// </summary>
    public static IServiceCollection AddCatalogPersistence(
        this IServiceCollection services,
        string connectionString,
        string? imageStoragePath = null,
        IngestionLlmOptions? ingestionLlmOptions = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        services.AddDbContext<CatalogDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(CatalogDbContext).Assembly.FullName);
                npgsql.MigrationsHistoryTable("__ef_migrations_history");
            }));
        services.AddScoped<IArtistStore, ArtistStore>();
        services.AddScoped<IArtistCatalogReadStore, ArtistCatalogReadStore>();
        services.AddScoped<IPersonCatalogReadStore, PersonCatalogReadStore>();
        services.AddScoped<ITitleCatalogReadStore, TitleCatalogReadStore>();
        services.AddScoped<ISongCatalogReadStore, SongCatalogReadStore>();
        services.AddScoped<IGlobalSearchReadStore, GlobalSearchReadStore>();
        services.AddScoped<ILineUpStore, LineUpStore>();
        services.AddScoped<ILineUpCatalogReadStore, LineUpCatalogReadStore>();
        services.AddScoped<ITitleStore, TitleStore>();
        services.AddScoped<ISongStore, SongStore>();
        services.AddScoped<ITitleSongStore, TitleSongStore>();
        services.AddScoped<ITitleTypeStore, TitleTypeStore>();
        services.AddScoped<IPersonStore, PersonStore>();
        services.AddScoped<IRoleStore, RoleStore>();
        services.AddScoped<ICreditStore, CreditStore>();
        services.AddScoped<IPersonActivityStore, PersonActivityStore>();
        services.AddScoped<IAliasStore, AliasStore>();
        services.AddScoped<IGenreStore, GenreStore>();
        services.AddScoped<IRecordingStore, RecordingStore>();
        services.AddScoped<IReleaseStore, ReleaseStore>();
        services.AddScoped<ICommunityStore, CommunityStore>();
        services.AddScoped<ISourceStore, SourceStore>();
        services.AddScoped<ICatalogReferenceStore, CatalogReferenceStore>();
        services.AddScoped<IDashboardStore, DashboardStore>();
        services.AddScoped<IRankingThresholdTierStore, RankingThresholdTierStore>();
        services.AddScoped<IImageStore, ImageStore>();
        services.AddScoped<IMergeStore, MergeStore>();
        services.AddScoped<IAuditAccessStore, AuditAccessStore>();
        services.AddScoped<IAgentDefinitionStore, AgentDefinitionStore>();
        services.AddScoped<IIngestionStore, IngestionStore>();
        // Robot-button ingestion (2026-12-13): AI-Gateway LLM client and
        // SSRF-guarded read-only web fetcher. Options come from host
        // configuration; unconfigured ingestion fails closed.
        services.AddSingleton(ingestionLlmOptions ?? new IngestionLlmOptions(null, null, null));
        services.AddHttpClient<IIngestionLlmClient, AiGatewayLlmClient>();
        services.AddHttpClient<IIngestionWebFetcher, GuardedWebFetcher>()
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false,
            });
        // Image bytes on disk/volume behind IImageStorage (owner decision
        // 2026-12-13); default under the application data directory.
        var resolvedImageStoragePath = string.IsNullOrWhiteSpace(imageStoragePath)
            ? Path.Combine(AppContext.BaseDirectory, "app-data", "images")
            : imageStoragePath;
        services.AddSingleton(new ImageStorageOptions(resolvedImageStoragePath));
        services.AddSingleton<IImageStorage, LocalDiskImageStorage>();
        services.AddScoped<ICatalogUnitOfWork, CatalogUnitOfWork>();
        return services;
    }
}
