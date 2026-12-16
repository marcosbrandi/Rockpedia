using Rockpedia.Application.Common;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.CatalogSearch;

public sealed record GlobalSearchItem(Guid Id, string Name, string Type, string Href, string? Context, bool MatchedByAlias);
public sealed record GlobalSearchGroup(string Type, string Label, int TotalCount, IReadOnlyList<GlobalSearchItem> Items);
public sealed record GlobalSearchResult(string Query, int Page, int PageSize, int TotalCount, IReadOnlyList<GlobalSearchGroup> Groups);
public sealed record SearchCatalogQuery(ActorContext? Actor, string? Query, string? Type, int Page, int PageSize);

public interface IGlobalSearchReadStore
{
    Task<IReadOnlyList<GlobalSearchGroup>> SearchAsync(
        string query, string normalizedQuery, string? type, bool includeUnpublished,
        int page, int pageSize, CancellationToken cancellationToken);
}

public sealed class GlobalSearchQueryHandlers(IGlobalSearchReadStore readStore)
{
    public const int MinimumQueryLength = 2;
    public const int MaximumQueryLength = 100;
    public const int MaximumPageSize = 50;

    public async Task<UseCaseResult<GlobalSearchResult>> HandleAsync(
        SearchCatalogQuery query, CancellationToken cancellationToken)
    {
        var term = query.Query?.Trim();
        if (string.IsNullOrWhiteSpace(term) || term.Length < MinimumQueryLength)
            return UseCaseResult<GlobalSearchResult>.ValidationFailed(
                $"Search query must contain at least {MinimumQueryLength} characters.");
        if (term.Length > MaximumQueryLength)
            return UseCaseResult<GlobalSearchResult>.ValidationFailed(
                $"Search query must contain at most {MaximumQueryLength} characters.");
        if (!CatalogUseCaseSupport.IsValidPage(query.Page, query.PageSize) ||
            query.PageSize > MaximumPageSize)
            return UseCaseResult<GlobalSearchResult>.ValidationFailed(
                $"Page must be at least 1 and page size between 1 and {MaximumPageSize}.");

        var type = string.IsNullOrWhiteSpace(query.Type) ? null : query.Type.Trim().ToLowerInvariant();
        if (type is not null && type is not ("artist" or "person" or "title" or "song"))
            return UseCaseResult<GlobalSearchResult>.ValidationFailed(
                "Type must be artist, person, title or song.");

        var groups = await readStore.SearchAsync(
            term, NameNormalization.Normalize(term), type,
            query.Actor?.IsAdmin == true, query.Page, query.PageSize, cancellationToken);

        return UseCaseResult<GlobalSearchResult>.Success(new GlobalSearchResult(
            term, query.Page, query.PageSize, groups.Sum(group => group.TotalCount), groups));
    }
}
