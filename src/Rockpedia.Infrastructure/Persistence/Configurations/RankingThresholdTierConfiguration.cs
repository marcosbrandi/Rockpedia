using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Community;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

internal sealed class RankingThresholdTierConfiguration
    : IEntityTypeConfiguration<RankingThresholdTier>
{
    public void Configure(EntityTypeBuilder<RankingThresholdTier> builder)
    {
        builder.ToTable("ranking_threshold_tiers", table =>
        {
            table.HasCheckConstraint("ck_ranking_threshold_tiers_order", "tier_order BETWEEN 1 AND 5");
            table.HasCheckConstraint("ck_ranking_threshold_tiers_registered_users", "minimum_registered_users >= 0");
            table.HasCheckConstraint("ck_ranking_threshold_tiers_global_votes", "minimum_global_votes >= 0");
            table.HasCheckConstraint("ck_ranking_threshold_tiers_item_votes", "minimum_item_votes BETWEEN 1 AND 10");
        });
        CatalogEntityConfiguration.ConfigureConcurrencyToken(builder);
        builder.HasKey(tier => tier.Id);
        builder.Property(tier => tier.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(tier => tier.Order).HasColumnName("tier_order").IsRequired();
        builder.Property(tier => tier.MinimumRegisteredUsers).HasColumnName("minimum_registered_users").IsRequired();
        builder.Property(tier => tier.MinimumGlobalVotes).HasColumnName("minimum_global_votes").IsRequired();
        builder.Property(tier => tier.MinimumItemVotes).HasColumnName("minimum_item_votes").IsRequired();
        builder.Property(tier => tier.CreatedAt).HasColumnName("created_at_utc").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(tier => tier.UpdatedAt).HasColumnName("updated_at_utc").HasColumnType("timestamp with time zone").IsRequired();
        builder.HasIndex(tier => tier.Order).IsUnique().HasDatabaseName("ux_ranking_threshold_tiers_order");
    }
}
