using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Common;
using Rockpedia.Application.TitleCatalog;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

/// <summary>
/// Server-side Title Releases / Formats projection. Pages distinct
/// Releases linked through ReleaseTitle, then loads only that page's
/// ReleaseMedia with their formats in one bounded query (no N+1).
/// </summary>
public sealed class TitleCatalogReadStore(CatalogDbContext dbContext)
    : ITitleCatalogReadStore
{
    public async Task<(IReadOnlyList<TitleReleaseItem> Items, int TotalCount)> GetReleasesAsync(
        Guid titleId,
        bool includeUnpublished,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var releases = from releaseTitle in dbContext.ReleaseTitles.AsNoTracking()
                       join release in dbContext.Releases.AsNoTracking()
                           on releaseTitle.ReleaseId equals release.Id
                       where releaseTitle.TitleId == titleId && !release.IsDeleted
                       select release;

        if (!includeUnpublished)
        {
            releases = releases.Where(release => release.Status == CatalogStatus.Published);
        }

        var distinctReleases = releases.Distinct();
        var totalCount = await distinctReleases.CountAsync(cancellationToken);
        var pageReleases = await distinctReleases
            .OrderBy(release => release.EditionName)
            .ThenBy(release => release.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        if (pageReleases.Count == 0)
        {
            return ([], totalCount);
        }

        var releaseIds = pageReleases.Select(release => release.Id).ToList();
        var mediaRows = await (from medium in dbContext.ReleaseMedia.AsNoTracking()
                               join format in dbContext.ReleaseFormats.AsNoTracking()
                                   on medium.ReleaseFormatId equals format.Id
                               where releaseIds.Contains(medium.ReleaseId) &&
                                     !medium.IsDeleted && !format.IsDeleted
                               orderby medium.Position, medium.Id
                               select new
                               {
                                   medium.ReleaseId,
                                   Item = new TitleReleaseFormatItem(
                                       medium.Id, format.Code, format.Name,
                                       medium.Position, medium.Identifier),
                               })
            .ToListAsync(cancellationToken);

        var formatsByRelease = mediaRows
            .GroupBy(row => row.ReleaseId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<TitleReleaseFormatItem>)group
                    .Select(row => row.Item).ToList());

        var result = pageReleases.Select(release => new TitleReleaseItem(
            release.Id,
            release.EditionName,
            PartialDateResult.From(release.ReleaseDate),
            release.CountryCode,
            release.RecordLabel,
            release.CatalogNumber,
            release.Barcode,
            release.Status.ToStorageValue(),
            formatsByRelease.GetValueOrDefault(release.Id, []))).ToList();

        return (result, totalCount);
    }
}
