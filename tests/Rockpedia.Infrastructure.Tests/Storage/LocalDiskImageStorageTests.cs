using Rockpedia.Infrastructure.Storage;

namespace Rockpedia.Infrastructure.Tests.Storage;

public sealed class LocalDiskImageStorageTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(), $"rockpedia-images-{Guid.CreateVersion7():N}");
    private readonly LocalDiskImageStorage _storage;
    private static readonly string Key = new string('b', 64) + ".png";

    public LocalDiskImageStorageTests() =>
        _storage = new LocalDiskImageStorage(new ImageStorageOptions(_root));

    [Fact]
    public async Task SaveOpenDelete_RoundTrips()
    {
        byte[] content = [1, 2, 3, 4];
        await _storage.SaveAsync(Key, content, CancellationToken.None);
        // Saving identical content again is a no-op, not an error.
        await _storage.SaveAsync(Key, content, CancellationToken.None);

        await using var stream = await _storage.OpenReadAsync(
            Key, CancellationToken.None);
        Assert.NotNull(stream);
        using var buffer = new MemoryStream();
        await stream!.CopyToAsync(buffer);
        Assert.Equal(content, buffer.ToArray());

        await _storage.DeleteAsync(Key, CancellationToken.None);
        Assert.Null(await _storage.OpenReadAsync(Key, CancellationToken.None));
    }

    [Theory]
    [InlineData("../escape.png")]
    [InlineData("not-a-hash.png")]
    [InlineData("bbbb.gif")]
    public async Task InvalidKeys_AreRejected(string key)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _storage.SaveAsync(key, new byte[] { 1 }, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _storage.OpenReadAsync(key, CancellationToken.None));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}
