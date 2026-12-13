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
    }
}
