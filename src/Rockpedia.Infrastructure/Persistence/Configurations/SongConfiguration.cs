using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

internal sealed class SongConfiguration : IEntityTypeConfiguration<Song>
{
    public void Configure(EntityTypeBuilder<Song> builder)
    {
        // Song is the composition; it has no Artist of its own. Artist
        // attribution arrives through Title/Recording in later slices.
        CatalogEntityConfiguration.Configure(builder, "songs");
        builder.Property(song => song.Name).HasColumnName("name").IsRequired();
        builder.Property(song => song.Description)
            .HasColumnName("description")
            .HasMaxLength(DescriptiveText.LongTextMaxLength);

        // P1-C record merge: merged_into_id self-FK with redirect.
        builder.Property(song => song.MergedIntoId).HasColumnName("merged_into_id");
        builder.HasOne<Song>()
            .WithMany()
            .HasForeignKey(song => song.MergedIntoId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(song => song.MergedIntoId)
            .HasDatabaseName("ix_songs_merged_into_id");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_songs_merged_into_not_self",
            "merged_into_id IS NULL OR merged_into_id <> id"));
    }
}
