using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Catalog;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

internal sealed class SongConfiguration : IEntityTypeConfiguration<Song>
{
    public void Configure(EntityTypeBuilder<Song> builder)
    {
        CatalogEntityConfiguration.Configure(builder, "songs");
        builder.Property(song => song.ArtistId).HasColumnName("artist_id").IsRequired();
        builder.Property(song => song.Name).HasColumnName("name").IsRequired();
        builder.HasOne<Artist>()
            .WithMany()
            .HasForeignKey(song => song.ArtistId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
