using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

internal sealed class ArtistConfiguration : IEntityTypeConfiguration<Artist>
{
    public void Configure(EntityTypeBuilder<Artist> builder)
    {
        CatalogEntityConfiguration.Configure(builder, "artists");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_artists_origin_country_code",
            "origin_country_code IS NULL OR origin_country_code ~ '^[A-Z]{2}$'"));
        builder.Property(artist => artist.Name).HasColumnName("name").IsRequired();
        builder.Property(artist => artist.Type).HasColumnName("type").IsRequired()
            .HasMaxLength(32)
            .HasConversion(type => type.ToStorageValue(), value => ArtistTypeExtensions.Parse(value));
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_artists_type", "type IN ('band','solo_artist','project')"));
        builder.Property(artist => artist.OriginCountryCode)
            .HasColumnName("origin_country_code").HasMaxLength(2);
        builder.Property(artist => artist.OriginCity)
            .HasColumnName("origin_city")
            .HasMaxLength(DescriptiveText.ShortTextMaxLength);
        PartialDateConfiguration.Configure(
            builder, artist => artist.FormedDate, "artists", "formed_date");
        PartialDateConfiguration.Configure(
            builder, artist => artist.EndedDate, "artists", "ended_date");
        builder.Property(artist => artist.Biography)
            .HasColumnName("biography")
            .HasMaxLength(DescriptiveText.LongTextMaxLength);

        // P1-C record merge: merged_into_id self-FK with redirect.
        builder.Property(artist => artist.MergedIntoId).HasColumnName("merged_into_id");
        builder.HasOne<Artist>()
            .WithMany()
            .HasForeignKey(artist => artist.MergedIntoId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(artist => artist.MergedIntoId)
            .HasDatabaseName("ix_artists_merged_into_id");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_artists_merged_into_not_self",
            "merged_into_id IS NULL OR merged_into_id <> id"));
    }
}
