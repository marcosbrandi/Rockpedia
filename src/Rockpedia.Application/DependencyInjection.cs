using Microsoft.Extensions.DependencyInjection;
using Rockpedia.Application.Artists;
using Rockpedia.Application.LineUps;
using Rockpedia.Application.Songs;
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
        services.AddScoped<ArtistCommandHandlers>();
        services.AddScoped<ArtistQueryHandlers>();
        services.AddScoped<LineUpCommandHandlers>();
        services.AddScoped<LineUpQueryHandlers>();
        services.AddScoped<TitleCommandHandlers>();
        services.AddScoped<TitleQueryHandlers>();
        services.AddScoped<SongCommandHandlers>();
        services.AddScoped<SongQueryHandlers>();
        services.AddScoped<TitleSongCommandHandlers>();
        services.AddScoped<TitleSongQueryHandlers>();
        services.AddScoped<TitleTypeCommandHandlers>();
        services.AddScoped<TitleTypeQueryHandlers>();
        return services;
    }
}
