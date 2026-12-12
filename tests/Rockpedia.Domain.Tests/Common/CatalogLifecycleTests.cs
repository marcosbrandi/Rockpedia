using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Tests.Common;

public sealed class CatalogLifecycleTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void New_record_starts_as_draft_with_uuid_v7_id()
    {
        var artist = Artist.Create("  Example Band  ", Now);

        Assert.Equal("Example Band", artist.Name);
        Assert.Equal(CatalogStatus.Draft, artist.Status);
        Assert.Equal("draft", artist.Status.ToStorageValue());
        Assert.False(artist.IsDeleted);
        Assert.Equal(7, artist.Id.Version);
    }

    [Fact]
    public void Publish_archive_republish_preserves_first_publication()
    {
        var song = Song.Create("Example Song", Now);
        var publishedAt = Now.AddDays(1);
        var republishedAt = Now.AddDays(3);

        song.Publish(publishedAt);
        song.Archive(Now.AddDays(2));
        song.Republish(republishedAt);

        Assert.Equal(CatalogStatus.Published, song.Status);
        Assert.Equal(publishedAt, song.FirstPublishedAt);
        Assert.Equal(republishedAt, song.PublishedAt);
    }

    [Theory]
    [InlineData("archive-draft")]
    [InlineData("republish-draft")]
    [InlineData("publish-published")]
    [InlineData("archive-archived")]
    public void Invalid_transitions_are_rejected(string scenario)
    {
        var artist = Artist.Create("Example Band", Now);
        if (scenario is "publish-published" or "archive-archived")
        {
            artist.Publish(Now);
        }

        if (scenario == "archive-archived")
        {
            artist.Archive(Now);
        }

        Assert.Throws<DomainException>(() =>
        {
            switch (scenario)
            {
                case "archive-draft":
                case "archive-archived":
                    artist.Archive(Now);
                    break;
                case "republish-draft":
                    artist.Republish(Now);
                    break;
                default:
                    artist.Publish(Now);
                    break;
            }
        });
    }

    [Fact]
    public void Soft_delete_is_orthogonal_to_lifecycle_and_restore_returns_to_prior_state()
    {
        var artist = Artist.Create("Example Band", Now);
        artist.Publish(Now);

        artist.SoftDelete(Now.AddDays(1));
        Assert.True(artist.IsDeleted);
        Assert.Equal(CatalogStatus.Published, artist.Status);
        Assert.Throws<DomainException>(() => artist.Archive(Now.AddDays(1)));

        artist.Restore(Now.AddDays(2));
        Assert.False(artist.IsDeleted);
        Assert.Equal(CatalogStatus.Published, artist.Status);
    }

    [Fact]
    public void Blank_names_are_rejected()
    {
        Assert.Throws<DomainException>(() => Artist.Create("   ", Now));
        Assert.Throws<DomainException>(() => Song.Create(string.Empty, Now));
    }
}
