using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

internal sealed class TitleConfiguration : IEntityTypeConfiguration<Title>
{
    public void Configure(EntityTypeBuilder<Title> builder)
    {
        CatalogEntityConfiguration.Configure(builder, "titles");
        builder.Property(title => title.ArtistId).HasColumnName("artist_id").IsRequired();
        builder.Property(title => title.TitleTypeId).HasColumnName("title_type_id").IsRequired();
        builder.Property(title => title.LineUpId).HasColumnName("line_up_id");
        builder.Property(title => title.Name).HasColumnName("name").IsRequired();
        PartialDateConfiguration.Configure(
            builder, title => title.OriginalReleaseDate, "titles",
            "original_release_date");
        builder.Property(title => title.Description)
            .HasColumnName("description")
            .HasMaxLength(DescriptiveText.LongTextMaxLength);
        builder.HasOne<Artist>()
            .WithMany()
            .HasForeignKey(title => title.ArtistId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(title => new { title.LineUpId, title.ArtistId })
            .HasDatabaseName("ix_titles_line_up_id_artist_id");
        builder.HasOne<LineUp>()
            .WithMany()
            .HasForeignKey(title => new { title.LineUpId, title.ArtistId })
            .HasPrincipalKey(lineUp => new { lineUp.Id, lineUp.ArtistId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TitleType>()
            .WithMany()
            .HasForeignKey(title => title.TitleTypeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(title => title.ArtistId)
            .HasDatabaseName("ix_titles_artist_id");
        builder.HasIndex(title => title.TitleTypeId)
            .HasDatabaseName("ix_titles_title_type_id");

        // P1-C record merge: merged_into_id self-FK with redirect.
        builder.Property(title => title.MergedIntoId).HasColumnName("merged_into_id");
        builder.HasOne<Title>()
            .WithMany()
            .HasForeignKey(title => title.MergedIntoId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(title => title.MergedIntoId)
            .HasDatabaseName("ix_titles_merged_into_id");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_titles_merged_into_not_self",
            "merged_into_id IS NULL OR merged_into_id <> id"));
    }
}
