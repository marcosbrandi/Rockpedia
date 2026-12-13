using System.Text.RegularExpressions;
using Rockpedia.Application.Images;

namespace Rockpedia.Infrastructure.Storage;

/// <summary>Where image bytes live on disk. The host supplies the path
/// from configuration (<c>Images:StoragePath</c>); in the final phase it
/// becomes a Compose volume, or the whole implementation is swapped for
/// object storage behind <see cref="IImageStorage"/>.</summary>
public sealed record ImageStorageOptions(string RootPath);

/// <summary>
/// Disk/volume image storage (owner decision 2026-12-13). Keys are
/// content-addressed (<c>{sha256}.{jpg|png|webp}</c>) and validated
/// against a strict pattern before touching the filesystem, so a key can
/// never escape the root directory (no path traversal, no client-chosen
/// names). Identical uploads share one file; writes go to a temporary
/// file first and are moved into place.
/// </summary>
public sealed partial class LocalDiskImageStorage(ImageStorageOptions options)
    : IImageStorage
{
    public async Task SaveAsync(
        string storageKey, ReadOnlyMemory<byte> content,
        CancellationToken cancellationToken)
    {
        var path = ResolvePath(storageKey);
        if (File.Exists(path))
        {
            return;
        }

        Directory.CreateDirectory(options.RootPath);
        var temporaryPath = Path.Combine(
            options.RootPath, $".{Guid.CreateVersion7():N}.tmp");
        try
        {
            await File.WriteAllBytesAsync(
                temporaryPath, content.ToArray(), cancellationToken);
            try
            {
                File.Move(temporaryPath, path);
            }
            catch (IOException) when (File.Exists(path))
            {
                // A concurrent upload of identical bytes won the race.
            }
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    public Task<Stream?> OpenReadAsync(
        string storageKey, CancellationToken cancellationToken)
    {
        var path = ResolvePath(storageKey);
        Stream? stream = File.Exists(path)
            ? new FileStream(
                path, FileMode.Open, FileAccess.Read, FileShare.Read,
                bufferSize: 81920, useAsync: true)
            : null;
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(
        string storageKey, CancellationToken cancellationToken)
    {
        var path = ResolvePath(storageKey);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private string ResolvePath(string storageKey)
    {
        if (!StorageKeyPattern().IsMatch(storageKey))
        {
            throw new ArgumentException(
                $"Invalid image storage key '{storageKey}'.", nameof(storageKey));
        }

        var root = Path.GetFullPath(options.RootPath);
        var path = Path.GetFullPath(Path.Combine(root, storageKey));
        if (!path.StartsWith(
                root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new ArgumentException(
                $"Image storage key '{storageKey}' escapes the storage root.",
                nameof(storageKey));
        }

        return path;
    }

    [GeneratedRegex("^[a-f0-9]{64}\\.(jpg|png|webp)$")]
    private static partial Regex StorageKeyPattern();
}
