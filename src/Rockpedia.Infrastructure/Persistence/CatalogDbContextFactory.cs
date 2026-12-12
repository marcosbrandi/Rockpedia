using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Rockpedia.Infrastructure.Persistence;

/// <summary>Design-time factory for EF Core migration tooling.</summary>
public sealed class CatalogDbContextFactory : IDesignTimeDbContextFactory<CatalogDbContext>
{
    public CatalogDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ROCKPEDIA_DB_CONNECTION_STRING")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__rockpedia-db")
            ?? "Host=localhost;Database=rockpedia-db;Username=postgres";

        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(CatalogDbContext).Assembly.FullName);
                npgsql.MigrationsHistoryTable("__ef_migrations_history");
            })
            .Options;
        return new CatalogDbContext(options);
    }
}
