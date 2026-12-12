using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Common;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

/// <summary>
/// Shared physical mapping for catalog entities (P1-A): UUIDv7 primary key,
/// physical <c>status</c> column, soft-delete flag and UTC timestamps.
/// </summary>
internal static class CatalogEntityConfiguration
{
    public static void Configure<TEntity>(EntityTypeBuilder<TEntity> builder, string tableName)
        where TEntity : CatalogEntity
    {
        builder.ToTable(tableName, table =>
            table.HasCheckConstraint(
                $"ck_{tableName}_status",
                "status IN ('draft', 'published', 'archived')"));

        builder.HasKey(entity => entity.Id);
        builder.Property(entity => entity.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(entity => entity.Status)
            .HasColumnName("status")
            .HasConversion(new CatalogStatusConverter())
            .IsRequired();
        builder.Property(entity => entity.IsDeleted)
            .HasColumnName("is_deleted")
            .HasDefaultValue(false)
            .IsRequired();
        builder.Property(entity => entity.CreatedAt)
            .HasColumnName("created_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.Property(entity => entity.UpdatedAt)
            .HasColumnName("updated_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.Property(entity => entity.FirstPublishedAt)
            .HasColumnName("first_published_at_utc")
            .HasColumnType("timestamp with time zone");
        builder.Property(entity => entity.PublishedAt)
            .HasColumnName("published_at_utc")
            .HasColumnType("timestamp with time zone");

        ConfigureConcurrencyToken(builder);
    }

    /// <summary>
    /// PostgreSQL xmin system column as the optimistic-concurrency token
    /// (slice-2 PR 2.4). Shadow property: no schema change, the column
    /// already exists on every table.
    /// </summary>
    public static void ConfigureConcurrencyToken<TEntity>(EntityTypeBuilder<TEntity> builder)
        where TEntity : class
    {
        builder.Property<uint>("xmin")
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate()
            .IsConcurrencyToken();
    }
}
