using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Catalog;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

/// <summary>
/// Gallery image metadata persistence (owner-approved designs,
/// 2026-12-13). Same physical conventions as the catalog (P1-A):
/// UUIDv7 keys, snake_case English names, soft-delete, RESTRICT foreign
/// keys, xmin concurrency. Exactly one owner foreign key (check
/// constraint), one live primary image per owner (partial unique
/// indexes) and an Admin-defined gallery position per image. Image
/// bytes are not stored in the database.
/// </summary>
internal sealed class CatalogImageConfiguration
    : IEntityTypeConfiguration<CatalogImage>
{
    public void Configure(EntityTypeBuilder<CatalogImage> builder)
    {
        AssociationConfiguration.Configure(builder, "catalog_images");
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_catalog_images_exactly_one_owner",
                "(CASE WHEN title_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN artist_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN person_id IS NOT NULL THEN 1 ELSE 0 END) = 1");
            table.HasCheckConstraint(
                "ck_catalog_images_content_type",
                "content_type IN ('image/jpeg', 'image/png', 'image/webp')");
            table.HasCheckConstraint(
                "ck_catalog_images_size_bytes",
                $"size_bytes BETWEEN 1 AND {CatalogImage.MaxSizeBytes}");
            table.HasCheckConstraint(
                "ck_catalog_images_dimensions",
                "(width IS NULL OR width > 0) AND " +
                "(height IS NULL OR height > 0)");
            table.HasCheckConstraint(
                "ck_catalog_images_credit_note_length",
                "credit_note IS NULL OR char_length(credit_note) " +
                $"BETWEEN 1 AND {CatalogImage.CreditNoteMaxLength}");
            table.HasCheckConstraint(
                "ck_catalog_images_caption_length",
                "caption IS NULL OR char_length(caption) " +
                $"BETWEEN 1 AND {CatalogImage.CaptionMaxLength}");
            table.HasCheckConstraint(
                "ck_catalog_images_position", "position > 0");
        });
        builder.Property(image => image.TitleId).HasColumnName("title_id");
        builder.Property(image => image.ArtistId).HasColumnName("artist_id");
        builder.Property(image => image.PersonId).HasColumnName("person_id");
        builder.Property(image => image.StorageKey)
            .HasColumnName("storage_key")
            .HasMaxLength(CatalogImage.StorageKeyMaxLength)
            .IsRequired();
        builder.Property(image => image.ContentType)
            .HasColumnName("content_type")
            .HasMaxLength(50)
            .IsRequired();
        builder.Property(image => image.SizeBytes)
            .HasColumnName("size_bytes").IsRequired();
        builder.Property(image => image.Width).HasColumnName("width");
        builder.Property(image => image.Height).HasColumnName("height");
        builder.Property(image => image.CreditNote)
            .HasColumnName("credit_note")
            .HasMaxLength(CatalogImage.CreditNoteMaxLength);
        builder.Property(image => image.Position)
            .HasColumnName("position").IsRequired();
        builder.Property(image => image.Caption)
            .HasColumnName("caption")
            .HasMaxLength(CatalogImage.CaptionMaxLength);
        builder.Property(image => image.IsPrimary)
            .HasColumnName("is_primary").IsRequired();
        builder.Property(image => image.UploadedBy)
            .HasColumnName("uploaded_by")
            .HasMaxLength(CatalogImage.UploadedByMaxLength)
            .IsRequired();
        builder.Property(image => image.UploadedAt)
            .HasColumnName("uploaded_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.Ignore(image => image.OwnerType);
        builder.Ignore(image => image.OwnerId);
        builder.HasOne<Title>()
            .WithMany()
            .HasForeignKey(image => image.TitleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Artist>()
            .WithMany()
            .HasForeignKey(image => image.ArtistId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Person>()
            .WithMany()
            .HasForeignKey(image => image.PersonId)
            .OnDelete(DeleteBehavior.Restrict);
        // One live primary image per owner (P1-A partial unique indexes).
        builder.HasIndex(image => image.TitleId)
            .IsUnique()
            .HasDatabaseName("ux_catalog_images_title_live")
            .HasFilter("NOT is_deleted AND is_primary AND title_id IS NOT NULL");
        builder.HasIndex(image => image.ArtistId)
            .IsUnique()
            .HasDatabaseName("ux_catalog_images_artist_live")
            .HasFilter("NOT is_deleted AND is_primary AND artist_id IS NOT NULL");
        builder.HasIndex(image => image.PersonId)
            .IsUnique()
            .HasDatabaseName("ux_catalog_images_person_live")
            .HasFilter("NOT is_deleted AND is_primary AND person_id IS NOT NULL");
        builder.HasIndex(image => new { image.TitleId, image.Position })
            .HasDatabaseName("ix_catalog_images_title_position")
            .HasFilter("NOT is_deleted AND title_id IS NOT NULL");
        builder.HasIndex(image => new { image.ArtistId, image.Position })
            .HasDatabaseName("ix_catalog_images_artist_position")
            .HasFilter("NOT is_deleted AND artist_id IS NOT NULL");
        builder.HasIndex(image => new { image.PersonId, image.Position })
            .HasDatabaseName("ix_catalog_images_person_position")
            .HasFilter("NOT is_deleted AND person_id IS NOT NULL");
        builder.HasIndex(image => image.StorageKey)
            .HasDatabaseName("ix_catalog_images_storage_key");
    }
}
