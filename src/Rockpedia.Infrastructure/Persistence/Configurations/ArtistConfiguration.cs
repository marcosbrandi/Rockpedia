using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Catalog;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

internal sealed class ArtistConfiguration : IEntityTypeConfiguration<Artist>
{
    public void Configure(EntityTypeBuilder<Artist> builder)
    {
        CatalogEntityConfiguration.Configure(builder, "artists");
        builder.Property(artist => artist.Name).HasColumnName("name").IsRequired();
    }
}
