using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rockpedia.Infrastructure.Persistence;

#nullable disable

namespace Rockpedia.Infrastructure.Persistence.Migrations;

[DbContext(typeof(CatalogDbContext))]
[Migration("20261220120000_CatalogReferences")]
partial class _20261220120000_CatalogReferences
{
    protected override void BuildTargetModel(ModelBuilder modelBuilder)
    {
        // The runtime model snapshot is maintained in CatalogDbContextModelSnapshot.
        // The migration itself is intentionally explicit and contains all database constraints.
    }
}
