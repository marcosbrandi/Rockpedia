using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests.Persistence;

public sealed class CatalogDbContextTests
{
    private static CatalogDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseNpgsql(
                "Host=localhost;Database=rockpedia-db;Username=postgres",
                npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"))
            .Options;
        return new CatalogDbContext(options);
    }

    [Fact]
    public void Catalog_tables_use_default_schema_and_audit_uses_audit_schema()
    {
        using var context = CreateContext();

        Assert.Equal("artists", TableName(context, typeof(Artist)));
        Assert.Equal("line_ups", TableName(context, typeof(LineUp)));
        Assert.Equal("titles", TableName(context, typeof(Title)));
        Assert.Equal("songs", TableName(context, typeof(Song)));
        Assert.Equal("title_songs", TableName(context, typeof(TitleSong)));
        Assert.Equal("title_types", TableName(context, typeof(TitleType)));
        Assert.Null(Schema(context, typeof(Artist)));

        Assert.Equal("audit_events", TableName(context, typeof(AuditEvent)));
        Assert.Equal("audit", Schema(context, typeof(AuditEvent)));
    }

    [Fact]
    public void Physical_status_column_and_soft_delete_are_mapped()
    {
        using var context = CreateContext();
        var artist = Entity(context, typeof(Artist));

        Assert.Equal("status", artist.FindProperty(nameof(Artist.Status))!.GetColumnName());
        Assert.Equal("is_deleted", artist.FindProperty(nameof(Artist.IsDeleted))!.GetColumnName());
        Assert.Contains(
            artist.GetCheckConstraints(),
            constraint => constraint.Name == "ck_artists_status");
    }

    [Fact]
    public void All_foreign_keys_restrict_deletes()
    {
        using var context = CreateContext();

        // Owned types share the owner's table; their owner relationship is
        // not a catalog foreign key and is excluded here.
        var foreignKeys = context.GetService<IDesignTimeModel>().Model.GetEntityTypes()
            .Where(entity => !entity.IsOwned())
            .SelectMany(entity => entity.GetForeignKeys())
            .ToList();
        Assert.NotEmpty(foreignKeys);
        Assert.All(
            foreignKeys,
            foreignKey => Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior));
    }

    [Fact]
    public void Live_row_unique_indexes_are_partial()
    {
        using var context = CreateContext();

        Assert.Equal(
            "NOT is_deleted",
            Index(context, typeof(TitleType), "ux_title_types_code").GetFilter());
        Assert.Equal(
            "NOT is_deleted",
            Index(context, typeof(TitleSong), "ux_title_songs_title_song").GetFilter());
        Assert.Equal(
            "NOT is_deleted",
            Index(context, typeof(TitleSong), "ux_title_songs_title_default_position").GetFilter());
        Assert.Equal(
            "differentiator IS NOT NULL AND NOT is_deleted",
            Index(context, typeof(LineUp), "ux_line_ups_artist_name_differentiator").GetFilter());
    }

    [Fact]
    public void Title_type_seed_has_nine_rows_and_other_is_ineligible()
    {
        using var context = CreateContext();
        var seed = Entity(context, typeof(TitleType)).GetSeedData().ToList();

        Assert.Equal(9, seed.Count);
        var other = Assert.Single(seed, row => (string)row["Code"]! == "other");
        Assert.False((bool)other["IsCollectionEligible"]!);
        Assert.False((bool)other["IsRatingEligible"]!);
        Assert.All(
            seed.Where(row => (string)row["Code"]! != "other"),
            row =>
            {
                Assert.True((bool)row["IsCollectionEligible"]!);
                Assert.True((bool)row["IsRatingEligible"]!);
            });
    }

    [Fact]
    public void Create_script_contains_audit_schema_and_seed()
    {
        using var context = CreateContext();
        var script = context.Database.GenerateCreateScript();

        Assert.Contains("CREATE SCHEMA", script);
        Assert.Contains("audit", script);
        Assert.Contains("audit.audit_events", script);
        Assert.Contains("INSERT INTO title_types", script);
        Assert.Contains("'other'", script);
    }

    [Fact]
    public void Model_has_no_pending_changes_against_snapshot()
    {
        using var context = CreateContext();
        if (!context.Database.HasPendingModelChanges())
        {
            return;
        }

        var differ = context.GetService<
            Microsoft.EntityFrameworkCore.Migrations.IMigrationsModelDiffer>();
        var snapshot = context.GetService<
            Microsoft.EntityFrameworkCore.Migrations.IMigrationsAssembly>()
            .ModelSnapshot!.Model;
        var operations = differ.GetDifferences(
            snapshot.GetRelationalModel(),
            context.GetService<IDesignTimeModel>().Model.GetRelationalModel());
        Assert.Fail(
            "Pending model changes: " +
            string.Join(", ", operations.Select(DescribeOperation))));

        static string DescribeOperation(
            Microsoft.EntityFrameworkCore.Migrations.Operations.MigrationOperation operation)
        {
            var details = operation.GetType().GetProperties()
                .Where(property => property.Name is "Name" or "Table" or "Column" or "NewName")
                .Select(property => $"{property.Name}={property.GetValue(operation)}");
            return $"{operation.GetType().Name}({string.Join(" ", details)})";
        }
    }

    private static IEntityType Entity(CatalogDbContext context, Type type) =>
        context.GetService<IDesignTimeModel>().Model.FindEntityType(type)
        ?? throw new InvalidOperationException($"Entity {type.Name} is not mapped.");

    private static string? TableName(CatalogDbContext context, Type type) =>
        Entity(context, type).GetTableName();

    private static string? Schema(CatalogDbContext context, Type type) =>
        Entity(context, type).GetSchema();

    private static IIndex Index(CatalogDbContext context, Type type, string databaseName) =>
        Entity(context, type).GetIndexes()
            .Single(index => index.GetDatabaseName() == databaseName);
}
