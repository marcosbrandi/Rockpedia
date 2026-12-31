using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Rockpedia.Application.Agents;
using Rockpedia.Application.Artists;
using Rockpedia.Application.ArtistCatalog;
using Rockpedia.Application.Auditing;
using Rockpedia.Application.Community;
using Rockpedia.Application.CatalogSearch;
using Rockpedia.Application.CatalogReferences;
using Rockpedia.Application.Dashboard;
using Rockpedia.Application.Credits;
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

namespace Rockpedia.Application;

public static class DependencyInjection
{
    /// <summary>Registers catalog use-case handlers (direct invocation, no mediator).</summary>
    public static IServiceCollection AddCatalogApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        // Live dashboard: no-op unless the host (Api) registers its
        // SignalR-backed notifier, which then wins as the later
        // registration for single-service resolution.
        services.TryAddSingleton<IDashboardChangeNotifier, NullDashboardChangeNotifier>();
        services.AddScoped<ArtistCommandHandlers>();
        services.AddScoped<ArtistQueryHandlers>();
        services.AddScoped<ArtistCatalogQueryHandlers>();
        services.AddScoped<GlobalSearchQueryHandlers>();
        services.AddScoped<PersonCatalogQueryHandlers>();
        services.AddScoped<TitleCatalogQueryHandlers>();
        services.AddScoped<SongCatalogQueryHandlers>();
        services.AddScoped<LineUpCommandHandlers>();
        services.AddScoped<LineUpQueryHandlers>();
        services.AddScoped<LineUpCatalogQueryHandlers>();
        services.AddScoped<TitleCommandHandlers>();
        services.AddScoped<TitleQueryHandlers>();
        services.AddScoped<SongCommandHandlers>();
        services.AddScoped<SongQueryHandlers>();
        services.AddScoped<TitleSongCommandHandlers>();
        services.AddScoped<TitleSongQueryHandlers>();
        services.AddScoped<TitleTypeCommandHandlers>();
        services.AddScoped<TitleTypeQueryHandlers>();
        services.AddScoped<PersonCommandHandlers>();
        services.AddScoped<PersonQueryHandlers>();
        services.AddScoped<RoleCommandHandlers>();
        services.AddScoped<RoleQueryHandlers>();
        services.AddScoped<CreditCommandHandlers>();
        services.AddScoped<CreditQueryHandlers>();
        services.AddScoped<PersonActivityCommandHandlers>();
        services.AddScoped<PersonActivityQueryHandlers>();
        services.AddScoped<AliasCommandHandlers>();
        services.AddScoped<AliasQueryHandlers>();
        services.AddScoped<GenreCommandHandlers>();
        services.AddScoped<GenreQueryHandlers>();
        services.AddScoped<RecordingCommandHandlers>();
        services.AddScoped<RecordingQueryHandlers>();
        services.AddScoped<ReleaseCommandHandlers>();
        services.AddScoped<ReleaseQueryHandlers>();
        services.AddScoped<CommunityCommandHandlers>();
        services.AddScoped<CommunityQueryHandlers>();
        services.AddScoped<SourceCommandHandlers>();
        services.AddScoped<SourceQueryHandlers>();
        services.AddScoped<CatalogReferenceCommandHandlers>();
        services.AddScoped<CatalogReferenceQueryHandlers>();
        services.AddScoped<DashboardQueryHandlers>();
        services.AddScoped<RankingSettingsHandlers>();
        services.AddScoped<ImageCommandHandlers>();
        services.AddScoped<ImageQueryHandlers>();
        services.AddScoped<MergeCommandHandlers>();
        services.AddScoped<AuditQueryHandlers>();
        services.AddScoped<AccessQueryHandlers>();
        services.AddScoped<AgentDefinitionHandlers>();
        services.AddScoped<IngestionHandlers>();
        services.AddScoped<IngestionExecutionService>();
        return services;
    }
}
