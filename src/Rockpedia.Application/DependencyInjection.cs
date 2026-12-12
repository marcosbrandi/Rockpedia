using Microsoft.Extensions.DependencyInjection;
using Rockpedia.Application.Artists;

namespace Rockpedia.Application;

public static class DependencyInjection
{
    /// <summary>Registers catalog use-case handlers (direct invocation, no mediator).</summary>
    public static IServiceCollection AddCatalogApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ArtistCommandHandlers>();
        services.AddScoped<ArtistQueryHandlers>();
        return services;
    }
}
