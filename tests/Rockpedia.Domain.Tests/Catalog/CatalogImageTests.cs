using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Tests.Catalog;

public sealed class CatalogImageTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 13, 8, 0, 0, TimeSpan.Zero);
    private static readonly string Key = new string('a', 64) + ".png";

    [Theory]
    [InlineData("title", ImageOwnerType.Title)]
    [InlineData("artist", ImageOwnerType.Artist)]
    [InlineData("person", ImageOwnerType.Person)]
    public void OwnerType_ParsesStorageValues(string value, ImageOwnerType expected)
    {
        Assert.Equal(expected, ImageOwnerTypeExtensions.ParseImageOwnerType(value));
        Assert.Equal(value, expected.ToStorageValue());
    }

    [Fact]
    public void Create_SetsExactlyOneOwner()
    {
        var titleId = Guid.CreateVersion7();
        var image = CatalogImage.Create(
            ImageOwnerType.Title, titleId, Key, "image/png", 1234,
            600, 600, "  Scan by the owner  ", "admin-1", Now);
        Assert.Equal(titleId, image.TitleId);
        Assert.Null(image.ArtistId);
        Assert.Null(image.PersonId);
        Assert.Equal(ImageOwnerType.Title, image.OwnerType);
        Assert.Equal(titleId, image.OwnerId);
        Assert.Equal("Scan by the owner", image.CreditNote);
        Assert.Equal(Now, image.UploadedAt);
        Assert.False(image.IsDeleted);
    }

    [Fact]
    public void Create_RejectsBadContentTypeSizeAndOwner()
    {
        var ownerId = Guid.CreateVersion7();
        Assert.Throws<DomainException>(() => CatalogImage.Create(
            ImageOwnerType.Artist, ownerId, Key, "image/gif", 100,
            null, null, null, "admin-1", Now));
        Assert.Throws<DomainException>(() => CatalogImage.Create(
            ImageOwnerType.Artist, ownerId, Key, "image/png", 0,
            null, null, null, "admin-1", Now));
        Assert.Throws<DomainException>(() => CatalogImage.Create(
            ImageOwnerType.Artist, ownerId, Key, "image/png",
            CatalogImage.MaxSizeBytes + 1, null, null, null, "admin-1", Now));
        Assert.Throws<DomainException>(() => CatalogImage.Create(
            ImageOwnerType.Person, Guid.Empty, Key, "image/png", 100,
            null, null, null, "admin-1", Now));
        Assert.Throws<DomainException>(() =>
            ImageOwnerTypeExtensions.ParseImageOwnerType("song"));
    }

    [Fact]
    public void CreditUpdateAndSoftDeleteRestore()
    {
        var image = CatalogImage.Create(
            ImageOwnerType.Person, Guid.CreateVersion7(), Key, "image/jpeg",
            100, null, null, null, "admin-1", Now);
        image.UpdateCreditNote("Photo: archive", Now.AddMinutes(1));
        Assert.Equal("Photo: archive", image.CreditNote);
        image.SoftDelete(Now.AddMinutes(2));
        Assert.True(image.IsDeleted);
        Assert.Throws<DomainException>(() =>
            image.UpdateCreditNote("x", Now.AddMinutes(3)));
        image.Restore(Now.AddMinutes(4));
        Assert.False(image.IsDeleted);
    }
}
