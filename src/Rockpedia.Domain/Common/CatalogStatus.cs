namespace Rockpedia.Domain.Common;

/// <summary>
/// Lifecycle state of a shared catalog record (owner decision P2-13).
/// The physical column is named <c>status</c> everywhere, with the
/// lowercase values returned by <see cref="CatalogStatusExtensions.ToStorageValue"/>.
/// </summary>
public enum CatalogStatus
{
    Draft,
    Published,
    Archived,
}

public static class CatalogStatusExtensions
{
    public static string ToStorageValue(this CatalogStatus status) => status switch
    {
        CatalogStatus.Draft => "draft",
        CatalogStatus.Published => "published",
        CatalogStatus.Archived => "archived",
        _ => throw new DomainException($"Unknown catalog status '{status}'."),
    };
}
