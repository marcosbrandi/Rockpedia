using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Catalog;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

internal sealed class CatalogReferenceConfiguration : IEntityTypeConfiguration<CatalogReference>
{
    public void Configure(EntityTypeBuilder<CatalogReference> builder)
    {
        AssociationConfiguration.Configure(builder, "catalog_references");
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_catalog_references_exactly_one_target",
                "(CASE WHEN artist_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN person_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN title_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN song_id IS NOT NULL THEN 1 ELSE 0 END) = 1");
            table.HasCheckConstraint(
                "ck_catalog_references_note_length",
                $"note IS NULL OR char_length(note) BETWEEN 1 AND {CatalogReference.NoteMaxLength}");
            table.HasCheckConstraint(
                "ck_catalog_references_locator_length",
                $"locator IS NULL OR char_length(locator) BETWEEN 1 AND {CatalogReference.LocatorMaxLength}");
        });
        builder.Property(x => x.SourceId).HasColumnName("source_id").IsRequired();
        builder.Property(x => x.ArtistId).HasColumnName("artist_id");
        builder.Property(x => x.PersonId).HasColumnName("person_id");
        builder.Property(x => x.TitleId).HasColumnName("title_id");
        builder.Property(x => x.SongId).HasColumnName("song_id");
        builder.Property(x => x.Note).HasColumnName("note").HasMaxLength(CatalogReference.NoteMaxLength);
        builder.Property(x => x.Locator).HasColumnName("locator").HasMaxLength(CatalogReference.LocatorMaxLength);
        builder.Ignore(x => x.TargetType);
        builder.Ignore(x => x.TargetId);
        builder.HasOne<Source>().WithMany().HasForeignKey(x => x.SourceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Artist>().WithMany().HasForeignKey(x => x.ArtistId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Person>().WithMany().HasForeignKey(x => x.PersonId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Title>().WithMany().HasForeignKey(x => x.TitleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Song>().WithMany().HasForeignKey(x => x.SongId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.SourceId).HasDatabaseName("ix_catalog_references_source_id");
        builder.HasIndex(x => x.ArtistId).HasDatabaseName("ix_catalog_references_artist_id");
        builder.HasIndex(x => x.PersonId).HasDatabaseName("ix_catalog_references_person_id");
        builder.HasIndex(x => x.TitleId).HasDatabaseName("ix_catalog_references_title_id");
        builder.HasIndex(x => x.SongId).HasDatabaseName("ix_catalog_references_song_id");
        builder.HasIndex(x => new { x.SourceId, x.ArtistId }).IsUnique()
            .HasFilter("is_deleted = false AND artist_id IS NOT NULL")
            .HasDatabaseName("ux_catalog_references_source_artist");
        builder.HasIndex(x => new { x.SourceId, x.PersonId }).IsUnique()
            .HasFilter("is_deleted = false AND person_id IS NOT NULL")
            .HasDatabaseName("ux_catalog_references_source_person");
        builder.HasIndex(x => new { x.SourceId, x.TitleId }).IsUnique()
            .HasFilter("is_deleted = false AND title_id IS NOT NULL")
            .HasDatabaseName("ux_catalog_references_source_title");
        builder.HasIndex(x => new { x.SourceId, x.SongId }).IsUnique()
            .HasFilter("is_deleted = false AND song_id IS NOT NULL")
            .HasDatabaseName("ux_catalog_references_source_song");
    }
}
