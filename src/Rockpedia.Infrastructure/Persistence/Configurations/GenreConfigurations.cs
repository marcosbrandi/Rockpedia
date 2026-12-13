using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

/// <summary>Deterministic seed identifiers for this slice, following the
/// title_types fixed-UUIDv7 pattern.</summary>
internal static class GenreSeedIds
{
    public static Guid GenreId(int index) =>
        Guid.Parse($"01940000-0000-7000-8000-{index + 1:D12}");

    public static readonly DateTimeOffset SeedTimestamp =
        new(2026, 12, 12, 0, 0, 0, TimeSpan.Zero);
}

internal sealed class GenreConfiguration : IEntityTypeConfiguration<Genre>
{
    public void Configure(EntityTypeBuilder<Genre> builder)
    {
        AssociationConfiguration.Configure(builder, "genres");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_genres_display_order", "display_order >= 0"));
        builder.Property(genre => genre.CanonicalName)
            .HasColumnName("canonical_name").IsRequired();
        builder.Property(genre => genre.NormalizedCanonicalName)
            .HasColumnName("normalized_canonical_name").IsRequired();
        builder.Property(genre => genre.Slug).HasColumnName("slug").IsRequired();
        builder.Property(genre => genre.ParentGenreId)
            .HasColumnName("parent_genre_id");
        builder.Property(genre => genre.Description)
            .HasColumnName("description")
            .HasMaxLength(Genre.DescriptionMaxLength);
        builder.Property(genre => genre.DisplayOrder)
            .HasColumnName("display_order").IsRequired();
        builder.Property(genre => genre.IsActive)
            .HasColumnName("is_active").HasDefaultValue(true).IsRequired();
        builder.HasOne<Genre>()
            .WithMany()
            .HasForeignKey(genre => genre.ParentGenreId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(genre => genre.NormalizedCanonicalName)
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_genres_normalized_canonical_name");
        builder.HasIndex(genre => genre.Slug)
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_genres_slug");
        builder.HasIndex(genre => genre.ParentGenreId);
        builder.HasData(Seed());
    }

    private static object[] Seed()
    {
        var indexByName = Genre.Seeds
            .Select((seed, index) => (seed.CanonicalName, index))
            .ToDictionary(entry => entry.CanonicalName, entry => entry.index);
        return Genre.Seeds
            .Select((seed, index) => (object)new
            {
                Id = GenreSeedIds.GenreId(index),
                CanonicalName = seed.CanonicalName,
                NormalizedCanonicalName = NameNormalization.Normalize(seed.CanonicalName),
                Slug = Genre.Slugify(seed.CanonicalName),
                ParentGenreId = seed.ParentCanonicalName is null
                    ? (Guid?)null
                    : GenreSeedIds.GenreId(indexByName[seed.ParentCanonicalName]),
                Description = (string?)null,
                DisplayOrder = index + 1,
                IsActive = true,
                IsDeleted = false,
                CreatedAt = GenreSeedIds.SeedTimestamp,
                UpdatedAt = GenreSeedIds.SeedTimestamp,
            })
            .ToArray();
    }
}

internal sealed class GenreAliasConfiguration : IEntityTypeConfiguration<GenreAlias>
{
    public void Configure(EntityTypeBuilder<GenreAlias> builder)
    {
        AssociationConfiguration.Configure(builder, "genre_aliases");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_genre_aliases_alias_type",
            "alias_type IN ('synonym', 'abbreviation', 'expanded_form', " +
            "'former_name', 'other')"));
        builder.Property(alias => alias.GenreId).HasColumnName("genre_id").IsRequired();
        builder.Property(alias => alias.Alias).HasColumnName("alias").IsRequired();
        builder.Property(alias => alias.NormalizedAlias)
            .HasColumnName("normalized_alias").IsRequired();
        builder.Property(alias => alias.AliasType)
            .HasColumnName("alias_type").IsRequired();
        builder.Property(alias => alias.Note).HasColumnName("note");
        builder.HasOne<Genre>()
            .WithMany()
            .HasForeignKey(alias => alias.GenreId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(alias => new { alias.GenreId, alias.NormalizedAlias })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_genre_aliases_genre_normalized_alias");
        builder.HasIndex(alias => alias.NormalizedAlias)
            .HasDatabaseName("ix_genre_aliases_normalized_alias");
    }
}

internal sealed class TitleGenreConfiguration : IEntityTypeConfiguration<TitleGenre>
{
    public void Configure(EntityTypeBuilder<TitleGenre> builder)
    {
        AssociationConfiguration.Configure(builder, "title_genres");
        builder.Property(titleGenre => titleGenre.TitleId)
            .HasColumnName("title_id").IsRequired();
        builder.Property(titleGenre => titleGenre.GenreId)
            .HasColumnName("genre_id").IsRequired();
        builder.HasOne<Title>()
            .WithMany()
            .HasForeignKey(titleGenre => titleGenre.TitleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Genre>()
            .WithMany()
            .HasForeignKey(titleGenre => titleGenre.GenreId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(titleGenre => new { titleGenre.TitleId, titleGenre.GenreId })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_title_genres_title_genre");
        builder.HasIndex(titleGenre => titleGenre.GenreId);
    }
}

internal sealed class SongGenreConfiguration : IEntityTypeConfiguration<SongGenre>
{
    public void Configure(EntityTypeBuilder<SongGenre> builder)
    {
        AssociationConfiguration.Configure(builder, "song_genres");
        builder.Property(songGenre => songGenre.SongId)
            .HasColumnName("song_id").IsRequired();
        builder.Property(songGenre => songGenre.GenreId)
            .HasColumnName("genre_id").IsRequired();
        builder.HasOne<Song>()
            .WithMany()
            .HasForeignKey(songGenre => songGenre.SongId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Genre>()
            .WithMany()
            .HasForeignKey(songGenre => songGenre.GenreId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(songGenre => new { songGenre.SongId, songGenre.GenreId })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_song_genres_song_genre");
        builder.HasIndex(songGenre => songGenre.GenreId);
    }
}
