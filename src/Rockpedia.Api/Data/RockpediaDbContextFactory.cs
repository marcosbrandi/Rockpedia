using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Rockpedia.Api.Data;

public sealed class RockpediaDbContextFactory : IDesignTimeDbContextFactory<RockpediaDbContext>
{
    public RockpediaDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: false)
            .AddUserSecrets<Program>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString =
            configuration.GetConnectionString("DefaultConnection") ??
            configuration.GetConnectionString("rockpedia");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Set ConnectionStrings:DefaultConnection (or ConnectionStrings:rockpedia) before creating a design-time DbContext.");
        }

        var optionsBuilder = new DbContextOptionsBuilder<RockpediaDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new RockpediaDbContext(optionsBuilder.Options);
    }
}
