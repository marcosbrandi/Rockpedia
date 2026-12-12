using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Common;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

/// <summary>
/// Shared Q6 partial-date owned mapping, mirroring the LineUp mapping:
/// <c>{prefix}</c> plus <c>{prefix}_precision</c> columns on the owner
/// table, with a check constraint for the stored form.
/// </summary>
internal static class PartialDateConfiguration
{
    private const string PartialDatePattern = "^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$";
    private const string PrecisionValues =
        "'exact', 'circa', 'before', 'after', 'on_or_before', 'on_or_after'";

    public static void Configure<TEntity>(
        EntityTypeBuilder<TEntity> builder,
        Expression<Func<TEntity, PartialDate?>> navigation,
        string tableName,
        string columnPrefix)
        where TEntity : class
    {
        builder.ToTable(table =>
            table.HasCheckConstraint(
                $"ck_{tableName}_{columnPrefix}",
                $"({columnPrefix} IS NULL AND {columnPrefix}_precision IS NULL) OR " +
                $"({columnPrefix} ~ '{PartialDatePattern}' AND " +
                $"{columnPrefix}_precision IN ({PrecisionValues}))"));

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
