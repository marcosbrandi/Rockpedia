using Rockpedia.Application.Common;
using Rockpedia.Application.Titles;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.TitleCatalog;

public sealed record TitleReleaseFormatItem(
    Guid MediumId, string FormatCode, string FormatName, int Position, string? Identifier);

public sealed record TitleReleaseItem(
    Guid Id,
    string? EditionName,
    PartialDateResult? ReleaseDate,
    string? CountryCode,
    string? RecordLabel,
    string? CatalogNumber,
    string? Barcode,
    string Status,
    IReadOnlyList<TitleReleaseFormatItem> Formats);

public sealed record TitleReleasesResult(
    IReadOnlyList<TitleReleaseItem> Items, int Page, int PageSize, int TotalCount);

public sealed record GetTitleReleasesQuery(
    ActorContext? Actor, Guid TitleId, int Page, int PageSize);

/// <summary>
/// Read-only persistence port for the Title Releases / Formats tab.
/// One bounded page of Releases plus one bounded media query for that page.
/// </summary>
public interface ITitleCatalogReadStore
{
    Task<(IReadOnlyList<TitleReleaseItem> Items, int TotalCount)> GetReleasesAsync(
        Guid titleId, bool includeUnpublished, int page, int pageSize,
        CancellationToken cancellationToken);
}

/// <summary>
/// Title-specific read slice. Public users see only Published Titles and
/// Releases; Admins can inspect Draft and Archived catalog records.
/// </summary>
public sealed class TitleCatalogQueryHandlers(
    ITitleStore titleStore,
    ITitleCatalogReadStore readStore)
{
    public const int MaxPageSize = 100;

    public async Task<UseCaseResult<TitleReleasesResult>> HandleAsync(
        GetTitleReleasesQuery query,
        CancellationToken cancellationToken)
    {
        if (!CatalogUseCaseSupport.IsValidPage(query.Page, query.PageSize))
        {
            return UseCaseResult<TitleReleasesResult>.ValidationFailed(
                $"Page must be at least 1 and page size between 1 and {MaxPageSize}.");
        }

        var includeUnpublished = query.Actor?.IsAdmin == true;
        var title = await titleStore.FindByIdAsync(
            query.TitleId, includeDeleted: true, cancellationToken);
        if (!IsVisible(title, includeUnpublished))
        {
            return UseCaseResult<TitleReleasesResult>.NotFound("Title not found.");
        }

        var (items, totalCount) = await readStore.GetReleasesAsync(
            query.TitleId, includeUnpublished, query.Page, query.PageSize,
            cancellationToken);

        return UseCaseResult<TitleReleasesResult>.Success(
            new TitleReleasesResult(items, query.Page, query.PageSize, totalCount));
    }

    private static bool IsVisible(Title? title, bool includeUnpublished) =>
        title is not null &&
        !title.IsDeleted &&
        title.MergedIntoId is null &&
        (includeUnpublished || title.Status == CatalogStatus.Published);
}
