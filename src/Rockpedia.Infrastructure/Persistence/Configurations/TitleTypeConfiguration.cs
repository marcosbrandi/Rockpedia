using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Catalog;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

internal sealed class TitleTypeConfiguration : IEntityTypeConfiguration<TitleType>
{
    private static readonly DateTimeOffset SeedTimestamp =
        new(2026, 12, 12, 0, 0, 0, TimeSpan.Zero);

    public void Configure(EntityTypeBuilder<TitleType> builder)
    {
        builder.ToTable("title_types");
        CatalogEntityConfiguration.ConfigureConcurrencyToken(builder);
        builder.HasKey(titleType => titleType.Id);
        builder.Property(titleType => titleType.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(titleType => titleType.Code).HasColumnName("code").IsRequired();
        builder.Property(titleType => titleType.Name).HasColumnName("name").IsRequired();
        builder.Property(titleType => titleType.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true)
            .IsRequired();
        builder.Property(titleType => titleType.IsCollectionEligible)
            .HasColumnName("is_collection_eligible")
            .HasDefaultValue(false)
            .IsRequired();
        builder.Property(titleType => titleType.IsRatingEligible)
            .HasColumnName("is_rating_eligible")
            .HasDefaultValue(false)
            .IsRequired();
        builder.Property(titleType => titleType.IsDeleted)
            .HasColumnName("is_deleted")
            .HasDefaultValue(false)
            .IsRequired();
        builder.Property(titleType => titleType.CreatedAt)
            .HasColumnName("created_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.Property(titleType => titleType.UpdatedAt)
            .HasColumnName("updated_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(titleType => titleType.Code)
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_title_types_code");

        builder.HasData(Seed());
    }

    /// <summary>
    /// Owner-approved seed (step 3.2 + slice-2 answer 6): every type is
    /// collection- and rating-eligible except <c>other</c>. Fixed UUIDv7
    /// identifiers keep the seed deterministic across environments.
    /// </summary>
    private static object[] Seed() =>
        TitleType.Seeds
            .Select((seed, index) => (object)new
            {
                Id = Guid.Parse($"01900000-0000-7000-8000-{index + 1:D12}"),
                seed.Code,
                seed.Name,
                IsActive = true,
                seed.IsCollectionEligible,
                seed.IsRatingEligible,
                IsDeleted = false,
                CreatedAt = SeedTimestamp,
                UpdatedAt = SeedTimestamp,
            })
            .ToArray();
}
