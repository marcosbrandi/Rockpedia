using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>Record a primary image belongs to (owner-approved design,
/// 2026-12-13: Title cover, Artist photo, Person photo).</summary>
public enum ImageOwnerType
{
    Title,
    Artist,
    Person,
}

public static class ImageOwnerTypeExtensions
{
    public static string ToStorageValue(this ImageOwnerType ownerType) =>
        ownerType switch
        {
            ImageOwnerType.Title => "title",
            ImageOwnerType.Artist => "artist",
            ImageOwnerType.Person => "person",
            _ => throw new DomainException(
                $"Unknown image owner type '{ownerType}'."),
        };

    public static ImageOwnerType ParseImageOwnerType(string value) =>
        value.Trim().ToLowerInvariant() switch
        {
            "title" => ImageOwnerType.Title,
            "artist" => ImageOwnerType.Artist,
            "person" => ImageOwnerType.Person,
            _ => throw new DomainException(
                $"Unknown image owner type '{value}'. Use 'title', 'artist' " +
                "or 'person'."),
        };
}

/// <summary>
/// Metadata for the single primary image of a Title, Artist or Person
/// (owner-approved design, 2026-12-13). The image bytes live behind the
/// storage abstraction (disk/volume now, object storage in the final
/// phase); this row only carries the storage key and descriptive
/// metadata. Exactly one owner foreign key is set, enforced in the
/// domain and by a database check constraint, and a partial unique
/// index keeps one live primary image per owner. Removal is a
/// soft-delete; replacing an image soft-deletes the previous row.
/// A gallery of several images per record is future work.
/// </summary>
public sealed class CatalogImage
{
    /// <summary>Maximum accepted upload size: 10 MB.</summary>
    public const long MaxSizeBytes = 10L * 1024 * 1024;
    public const int CreditNoteMaxLength = 500;
    public const int UploadedByMaxLength = 200;
    public const int StorageKeyMaxLength = 200;

    public const string JpegContentType = "image/jpeg";
    public const string PngContentType = "image/png";
    public const string WebpContentType = "image/webp";

    private CatalogImage()
    {
    }

    private CatalogImage(
        Guid? titleId,
        Guid? artistId,
        Guid? personId,
        string storageKey,
        string contentType,
        long sizeBytes,
        int? width,
        int? height,
        string? creditNote,
        string uploadedBy,
        DateTimeOffset uploadedAt)
    {
        Id = Guid.CreateVersion7();
        TitleId = titleId;
        ArtistId = artistId;
        PersonId = personId;
        StorageKey = storageKey;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        Width = width;
        Height = height;
        CreditNote = creditNote;
        UploadedBy = uploadedBy;
        UploadedAt = uploadedAt;
        CreatedAt = uploadedAt;
        UpdatedAt = uploadedAt;
    }

    public Guid Id { get; private set; }

    public Guid? TitleId { get; private set; }

    public Guid? ArtistId { get; private set; }

    public Guid? PersonId { get; private set; }

    /// <summary>Opaque key understood only by the storage implementation;
    /// never a filesystem path or a public URL.</summary>
    public string StorageKey { get; private set; } = string.Empty;

    public string ContentType { get; private set; } = string.Empty;

    public long SizeBytes { get; private set; }

    public int? Width { get; private set; }

    public int? Height { get; private set; }

    /// <summary>Optional credit/source note shown with the image.</summary>
    public string? CreditNote { get; private set; }

    public string UploadedBy { get; private set; } = string.Empty;

    public DateTimeOffset UploadedAt { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public ImageOwnerType OwnerType =>
        TitleId is not null
            ? ImageOwnerType.Title
            : ArtistId is not null
                ? ImageOwnerType.Artist
                : ImageOwnerType.Person;

    public Guid OwnerId => TitleId ?? ArtistId ?? PersonId ?? Guid.Empty;

    /// <summary>Record merge repointing; the owner kind never changes.</summary>
    public void RepointOwner(Guid ownerId, DateTimeOffset now)
    {
        Guard.RequiredId(ownerId, "Image owner id");
        if (TitleId is not null) { TitleId = ownerId; }
        else if (ArtistId is not null) { ArtistId = ownerId; }
        else { PersonId = ownerId; }
        UpdatedAt = now;
    }

    public static CatalogImage Create(
        ImageOwnerType ownerType,
        Guid ownerId,
        string storageKey,
        string contentType,
        long sizeBytes,
        int? width,
        int? height,
        string? creditNote,
        string uploadedBy,
        DateTimeOffset now)
    {
        Guard.RequiredId(ownerId, "Image owner id");
        return new CatalogImage(
            ownerType == ImageOwnerType.Title ? ownerId : null,
            ownerType == ImageOwnerType.Artist ? ownerId : null,
            ownerType == ImageOwnerType.Person ? ownerId : null,
            NormalizeStorageKey(storageKey),
            NormalizeContentType(contentType),
            ValidateSize(sizeBytes),
            ValidateDimension(width, "Image width"),
            ValidateDimension(height, "Image height"),
            DescriptiveText.OptionalShortText(
                creditNote, "Credit note", CreditNoteMaxLength),
            NormalizeUploadedBy(uploadedBy),
            now);
    }

    public void UpdateCreditNote(string? creditNote, DateTimeOffset now)
    {
        EnsureNotDeleted(nameof(UpdateCreditNote));
        CreditNote = DescriptiveText.OptionalShortText(
            creditNote, "Credit note", CreditNoteMaxLength);
        UpdatedAt = now;
    }

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The image is already deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("The image is not deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }

    private static string NormalizeStorageKey(string storageKey)
    {
        var value = Guard.RequiredText(storageKey, "Storage key");
        if (value.Length > StorageKeyMaxLength)
        {
            throw new DomainException(
                $"Storage key must be at most {StorageKeyMaxLength} characters.");
        }

        return value;
    }

    private static string NormalizeContentType(string contentType)
    {
        var value = Guard.RequiredText(contentType, "Content type")
            .ToLowerInvariant();
        return value switch
        {
            JpegContentType or PngContentType or WebpContentType => value,
            _ => throw new DomainException(
                "Only JPEG, PNG and WebP images are accepted."),
        };
    }

    private static long ValidateSize(long sizeBytes)
    {
        if (sizeBytes <= 0)
        {
            throw new DomainException("Image content is empty.");
        }

        if (sizeBytes > MaxSizeBytes)
        {
            throw new DomainException(
                $"Image must be at most {MaxSizeBytes / (1024 * 1024)} MB.");
        }

        return sizeBytes;
    }

    private static int? ValidateDimension(int? dimension, string fieldName)
    {
        if (dimension is not null && dimension <= 0)
        {
            throw new DomainException($"{fieldName} must be positive.");
        }

        return dimension;
    }

    private static string NormalizeUploadedBy(string uploadedBy)
    {
        var value = Guard.RequiredText(uploadedBy, "Uploaded by");
        if (value.Length > UploadedByMaxLength)
        {
            throw new DomainException(
                $"Uploaded by must be at most {UploadedByMaxLength} characters.");
        }

        return value;
    }

    private void EnsureNotDeleted(string operation)
    {
        if (IsDeleted)
        {
            throw new DomainException(
                $"Deleted image cannot perform {operation}.");
        }
    }
}
