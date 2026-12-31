using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Tests.Catalog;

public sealed class ArtistTypeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(ArtistType.Band, "band")]
    [InlineData(ArtistType.SoloArtist, "solo_artist")]
    [InlineData(ArtistType.Project, "project")]
    public void Artist_type_round_trips_storage_value(ArtistType type, string storage)
    {
        Assert.Equal(storage, type.ToStorageValue());
        Assert.Equal(type, ArtistTypeExtensions.Parse(storage));
        Assert.Equal(type, Artist.Create("Example", Now, type: type).Type);
    }

    [Fact]
    public void Unknown_artist_type_is_rejected()
    {
        Assert.Throws<DomainException>(() => ArtistTypeExtensions.Parse("duo"));
    }
}
