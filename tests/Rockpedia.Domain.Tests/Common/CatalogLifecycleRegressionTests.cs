using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Tests.Common;

public sealed class CatalogLifecycleRegressionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("draft")]
    [InlineData("published")]
    [InlineData("archived")]
    public void Delete_and_restore_preserve_lifecycle_and_publication_dates(string state)
    {
        var artist = Artist.Create("Example", Now);
        if (state != "draft")
            artist.Publish(Now.AddDays(1));
        if (state == "archived")
            artist.Archive(Now.AddDays(2));

        var status = artist.Status;
        var first = artist.FirstPublishedAt;
        var published = artist.PublishedAt;
        artist.SoftDelete(Now.AddDays(3));
        Assert.Throws<DomainException>(() => artist.SoftDelete(Now.AddDays(4)));
        Assert.Throws<DomainException>(() => artist.Publish(Now.AddDays(4)));
        Assert.Throws<DomainException>(() => artist.Archive(Now.AddDays(4)));
        Assert.Throws<DomainException>(() => artist.Republish(Now.AddDays(4)));

        artist.Restore(Now.AddDays(5));
        Assert.False(artist.IsDeleted);
        Assert.Equal(status, artist.Status);
        Assert.Equal(first, artist.FirstPublishedAt);
        Assert.Equal(published, artist.PublishedAt);
        Assert.Equal(Now.AddDays(5), artist.UpdatedAt);
        Assert.Throws<DomainException>(() => artist.Restore(Now.AddDays(6)));
    }

    [Fact]
    public void Role_alias_rejects_invalid_input_and_preserves_identity_on_restore()
    {
        var roleId = Guid.CreateVersion7();
        Assert.Throws<DomainException>(() => RoleAlias.Create(Guid.Empty, "Alias", null, Now));
        Assert.Throws<DomainException>(() => RoleAlias.Create(roleId, "  ", null, Now));
        var alias = RoleAlias.Create(roleId, "  Lead   Singer ", " historical ", Now);
        var id = alias.Id;
        Assert.Equal("Lead Singer", alias.Alias);
        Assert.Equal("lead singer", alias.NormalizedAlias);
        Assert.Equal("historical", alias.Note);
        Assert.Throws<DomainException>(() => alias.Restore(Now));
        alias.SoftDelete(Now.AddDays(1));
        Assert.Throws<DomainException>(() => alias.SoftDelete(Now.AddDays(2)));
        alias.Restore(Now.AddDays(3));
        Assert.False(alias.IsDeleted);
        Assert.Equal(id, alias.Id);
        Assert.Equal(roleId, alias.RoleId);
        Assert.Equal(Now.AddDays(3), alias.UpdatedAt);
    }

    [Fact]
    public void Genre_alias_rejects_invalid_input_and_preserves_identity_on_restore()
    {
        var genreId = Guid.CreateVersion7();
        Assert.Throws<DomainException>(() => GenreAlias.Create(Guid.Empty, "Alias", GenreAliasType.Synonym, null, Now));
        Assert.Throws<DomainException>(() => GenreAlias.Create(genreId, "  ", GenreAliasType.Synonym, null, Now));
        var alias = GenreAlias.Create(genreId, "  Hair   Metal ", GenreAliasType.Synonym, null, Now);
        var id = alias.Id;
        Assert.Equal("hair metal", alias.NormalizedAlias);
        Assert.Throws<DomainException>(() => alias.Restore(Now));
        alias.SoftDelete(Now.AddDays(1));
        Assert.Throws<DomainException>(() => alias.SoftDelete(Now.AddDays(2)));
        alias.Restore(Now.AddDays(3));
        Assert.False(alias.IsDeleted);
        Assert.Equal(id, alias.Id);
        Assert.Equal(genreId, alias.GenreId);
        Assert.Equal(Now.AddDays(3), alias.UpdatedAt);
    }
}
