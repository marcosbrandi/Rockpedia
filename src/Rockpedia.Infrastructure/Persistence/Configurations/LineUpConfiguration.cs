using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

internal sealed class LineUpConfiguration : IEntityTypeConfiguration<LineUp>
{
    private const string PartialDatePattern = "^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$";
    private const string PrecisionValues =
        "'exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'";

    public void Configure(EntityTypeBuilder<LineUp> builder)
    {
        CatalogEntityConfiguration.Configure(builder, "line_ups");
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_line_ups_differentiator_length",
                "differentiator IS NULL OR char_length(differentiator) <= 32");
            table.HasCheckConstraint(
                "ck_line_ups_start_date",
                $"(start_date IS NULL AND start_date_precision IS NULL) OR " +
                $"(start_date ~ '{PartialDatePattern}' AND start_date_precision IN ({PrecisionValues}))");
            table.HasCheckConstraint(
                "ck_line_ups_end_date",
                $"(end_date IS NULL AND end_date_precision IS NULL) OR " +
                $"(end_date ~ '{PartialDatePattern}' AND end_date_precision IN ({PrecisionValues}))");
        });

        builder.Property(lineUp => lineUp.ArtistId).HasColumnName("artist_id").IsRequired();
        builder.Property(lineUp => lineUp.Name).HasColumnName("name").IsRequired();
        builder.Property(lineUp => lineUp.Differentiator)
            .HasColumnName("differentiator")
            .HasMaxLength(32);

        ConfigurePartialDate(builder, lineUp => lineUp.StartDate, "start_date");
        ConfigurePartialDate(builder, lineUp => lineUp.EndDate, "end_date");

        builder.HasOne<Artist>()
            .WithMany()
            .HasForeignKey(lineUp => lineUp.ArtistId)
            .OnDelete(DeleteBehavior.Restrict);

        // Q8: differentiator uniqueness among live, differentiated line-ups.
        // Composite principal key lets Titles enforce same-Artist ownership in the database.
        builder.HasAlternateKey(lineUp => new { lineUp.Id, lineUp.ArtistId })
            .HasName("ak_line_ups_id_artist_id");

        builder.HasIndex(lineUp => new { lineUp.ArtistId, lineUp.Name, lineUp.Differentiator })
            .IsUnique()
            .HasFilter("differentiator IS NOT NULL AND NOT is_deleted")
            .HasDatabaseName("ux_line_ups_artist_name_differentiator");
    }

    private static void ConfigurePartialDate(
        EntityTypeBuilder<LineUp> builder,
        System.Linq.Expressions.Expression<Func<LineUp, PartialDate?>> navigation,
        string columnPrefix)
    {
        builder.OwnsOne(navigation, owned =>
        {
            owned.Property(partialDate => partialDate.Value)
                .HasColumnName(columnPrefix)
                .HasMaxLength(10);
            owned.Property(partialDate => partialDate.Precision)
                .HasColumnName($"{columnPrefix}_precision")
                .HasConversion(new PartialDatePrecisionConverter());
            owned.Ignore(partialDate => partialDate.Year);
            owned.Ignore(partialDate => partialDate.Month);
            owned.Ignore(partialDate => partialDate.Day);
        });
        builder.Navigation(navigation).IsRequired(false);
    }
}
