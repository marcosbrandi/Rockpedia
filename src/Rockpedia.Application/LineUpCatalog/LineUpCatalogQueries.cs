using Rockpedia.Application.Common;
using Rockpedia.Application.LineUps;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.LineUpCatalog;

public sealed record LineUpDiscographyItem(
    Guid Id, string Name, Guid TitleTypeId, PartialDateResult? OriginalReleaseDate, string Status)
{
    public static LineUpDiscographyItem From(Title title) => new(
        title.Id, title.Name, title.TitleTypeId,
        PartialDateResult.From(title.OriginalReleaseDate), title.Status.ToStorageValue());
}

public sealed record LineUpDiscographyResult(
    IReadOnlyList<LineUpDiscographyItem> Items, int Page, int PageSize, int TotalCount);

public sealed record LineUpSongbookTitleAppearance(Guid Id, string Name, string Status);

public sealed record LineUpSongbookItem(
    Guid Id, string Name, string Status, IReadOnlyList<LineUpSongbookTitleAppearance> AppearsOn);

public sealed record LineUpSongbookResult(
    IReadOnlyList<LineUpSongbookItem> Items, int Page, int PageSize, int TotalCount);

public sealed record GetLineUpDiscographyQuery(ActorContext? Actor, Guid LineUpId, int Page, int PageSize);
public sealed record GetLineUpSongbookQuery(ActorContext? Actor, Guid LineUpId, int Page, int PageSize);

public interface ILineUpCatalogReadStore
{
    Task<(IReadOnlyList<Title> Items, int TotalCount)> GetDiscographyAsync(
        Guid lineUpId, bool includeUnpublished, int page, int pageSize, CancellationToken cancellationToken);
    Task<(IReadOnlyList<LineUpSongbookItem> Items, int TotalCount)> GetSongbookAsync(
        Guid lineUpId, bool includeUnpublished, int page, int pageSize, CancellationToken cancellationToken);
}

public sealed class LineUpCatalogQueryHandlers(
    ILineUpStore lineUpStore, ILineUpCatalogReadStore readStore)
{
    public const int MaxPageSize = 100;

    public async Task<UseCaseResult<LineUpDiscographyResult>> HandleAsync(
        GetLineUpDiscographyQuery query, CancellationToken cancellationToken)
    {
        if (!CatalogUseCaseSupport.IsValidPage(query.Page, query.PageSize))
            return UseCaseResult<LineUpDiscographyResult>.ValidationFailed(
                $"Page must be at least 1 and page size between 1 and {MaxPageSize}.");

        var includeUnpublished = query.Actor?.IsAdmin == true;
        var lineUp = await lineUpStore.FindByIdAsync(query.LineUpId, includeDeleted: true, cancellationToken);
        if (!IsVisible(lineUp, includeUnpublished))
            return UseCaseResult<LineUpDiscographyResult>.NotFound("Line-up not found.");

        var (items, total) = await readStore.GetDiscographyAsync(
            query.LineUpId, includeUnpublished, query.Page, query.PageSize, cancellationToken);
        return UseCaseResult<LineUpDiscographyResult>.Success(
            new LineUpDiscographyResult(items.Select(LineUpDiscographyItem.From).ToList(),
                query.Page, query.PageSize, total));
    }

    public async Task<UseCaseResult<LineUpSongbookResult>> HandleAsync(
        GetLineUpSongbookQuery query, CancellationToken cancellationToken)
    {
        if (!CatalogUseCaseSupport.IsValidPage(query.Page, query.PageSize))
            return UseCaseResult<LineUpSongbookResult>.ValidationFailed(
                $"Page must be at least 1 and page size between 1 and {MaxPageSize}.");

        var includeUnpublished = query.Actor?.IsAdmin == true;
        var lineUp = await lineUpStore.FindByIdAsync(query.LineUpId, includeDeleted: true, cancellationToken);
        if (!IsVisible(lineUp, includeUnpublished))
            return UseCaseResult<LineUpSongbookResult>.NotFound("Line-up not found.");

        var (items, total) = await readStore.GetSongbookAsync(
            query.LineUpId, includeUnpublished, query.Page, query.PageSize, cancellationToken);
        return UseCaseResult<LineUpSongbookResult>.Success(
            new LineUpSongbookResult(items, query.Page, query.PageSize, total));
    }

    private static bool IsVisible(LineUp? lineUp, bool includeUnpublished) =>
        lineUp is not null && !lineUp.IsDeleted &&
        (includeUnpublished || lineUp.Status == CatalogStatus.Published);
}
