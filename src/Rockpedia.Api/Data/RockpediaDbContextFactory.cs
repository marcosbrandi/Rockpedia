using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Rockpedia.Api.Data;

public class RockpediaDbContextFactory : IDesignTimeDbContextFactory<RockpediaDbContext>
{
    public RockpediaDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<RockpediaDbContext>();
        
        // Use a placeholder connection string for migrations
        // The actual connection will be provided via user-secrets at runtime
        optionsBuilder.UseNpgsql("Host=localhost;Database=rockpedia;Username=postgres;Password=postgres");

        return new RockpediaDbContext(optionsBuilder.Options);
    }
}
