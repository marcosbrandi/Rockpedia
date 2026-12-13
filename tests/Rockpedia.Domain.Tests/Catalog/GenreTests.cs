using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Tests.Catalog;

public sealed class GenreTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Genre_seed_has_twelve_roots_and_named_subgenres()
    {
        Assert.Equal(36, Genre.Seeds.Count);
        Assert.Equal(12, Genre.Seeds.Count(seed => seed.ParentCanonicalName is null));
        Assert.Contains(Genre.Seeds, seed =>
            seed.CanonicalName == "Classic Rock" && seed.ParentCanonicalName is null);
        Assert.Contains(Genre.Seeds, seed =>
            seed.CanonicalName == "NWOBHM" && seed.ParentCanonicalName == "Heavy Metal");
        Assert.Contains(Genre.Seeds, seed =>
            seed.CanonicalName == "Grunge" && seed.ParentCanonicalName == "Alternative Rock");
        Assert.Contains(Genre.Seeds, seed =>
            seed.CanonicalName == "Krautrock" &&
            seed.ParentCanonicalName == "Progressive Rock");
        Assert.Contains(Genre.Seeds, seed =>
            seed.CanonicalName == "Hardcore Punk" && seed.ParentCanonicalName == "Punk Rock");
        // Hard Rock starts without children (step 3.3).
        Assert.DoesNotContain(Genre.Seeds, seed => seed.ParentCanonicalName == "Hard Rock");
        // Every parent is itself a root: maximum depth two.
        var roots = Genre.Seeds
            .Where(seed => seed.ParentCanonicalName is null)
            .Select(seed => seed.CanonicalName)
            .ToHashSet();
        Assert.All(
            Genre.Seeds.Where(seed => seed.ParentCanonicalName is not null),
            seed => Assert.Contains(seed.ParentCanonicalName!, roots));
    }

    [Fact]
    public void Genre_rename_keeps_slug_and_updates_normalized_name()
    {
        var genre = Genre.Create("Heavy  Metal", null, null, 1, Now);
        Assert.Equal("Heavy Metal", genre.CanonicalName);
        Assert.Equal("heavy-metal", genre.Slug);
        Assert.Equal("heavy metal", genre.NormalizedCanonicalName);
        Assert.True(genre.IsActive);

        genre.Rename("Metal", Now);
        Assert.Equal("heavy-metal", genre.Slug);
        Assert.Equal("metal", genre.NormalizedCanonicalName);
    }

    [Fact]
    public void Genre_cannot_be_its_own_parent()
    {
        var genre = Genre.Create("Doom Metal", Guid.CreateVersion7(), null, 1, Now);
        Assert.Throws<DomainException>(() => genre.SetParent(genre.Id, Now));
        genre.SetParent(null, Now);
        Assert.Null(genre.ParentGenreId);
    }

    [Fact]
    public void Genre_deactivate_and_soft_delete_are_distinct()
    {
        var genre = Genre.Create("Zeuhl", Guid.CreateVersion7(), null, 1, Now);
        genre.Deactivate(Now);
        Assert.False(genre.IsActive);
        Assert.False(genre.IsDeleted);
        genre.Activate(Now);
        Assert.True(genre.IsActive);

        genre.SoftDelete(Now);
        Assert.True(genre.IsDeleted);
        Assert.Throws<DomainException>(() => genre.SoftDelete(Now));
        genre.Restore(Now);
        Assert.False(genre.IsDeleted);
    }

    [Fact]
    public void Genre_alias_is_typed_and_normalized()
    {
        var alias = GenreAlias.Create(
            Guid.CreateVersion7(), "  Hair   Metal ", GenreAliasType.Synonym, null, Now);
        Assert.Equal("Hair Metal", alias.Alias);
        Assert.Equal("hair metal", alias.NormalizedAlias);
        Assert.Equal("synonym", alias.AliasType);
        Assert.Throws<DomainException>(() =>
            GenreAliasTypeExtensions.ParseGenreAliasType("translation"));
    }

    [Fact]
    public void Title_and_song_genre_assignments_are_independent_rows()
    {
        var genreId = Guid.CreateVersion7();
        var titleGenre = TitleGenre.Create(Guid.CreateVersion7(), genreId, Now);
        var songGenre = SongGenre.Create(Guid.CreateVersion7(), genreId, Now);
        Assert.Equal(genreId, titleGenre.GenreId);
        Assert.Equal(genreId, songGenre.GenreId);
        titleGenre.SoftDelete(Now);
        Assert.True(titleGenre.IsDeleted);
        Assert.False(songGenre.IsDeleted);
    }
}
