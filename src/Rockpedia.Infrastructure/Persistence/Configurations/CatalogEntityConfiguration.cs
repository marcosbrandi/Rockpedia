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
        builder.Property(entity => entity.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.Property(entity => entity.UpdatedAtUtc)
            .HasColumnName("updated_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.Property(entity => entity.FirstPublishedAtUtc)
            .HasColumnName("first_published_at_utc")
            .HasColumnType("timestamp with time zone");
        builder.Property(entity => entity.PublishedAtUtc)
            .HasColumnName("published_at_utc")
            .HasColumnType("timestamp with time zone");
    }
}
