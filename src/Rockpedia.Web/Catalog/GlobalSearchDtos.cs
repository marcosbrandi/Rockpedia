namespace Rockpedia.Web.Catalog;

public sealed record GlobalSearchItemDto(
    Guid Id, string Name, string Type, string Href, string? Context, bool MatchedByAlias);

public sealed record GlobalSearchGroupDto(
    string Type, string Label, int TotalCount, IReadOnlyList<GlobalSearchItemDto> Items);

public sealed record GlobalSearchResultDto(
    string Query, int Page, int PageSize, int TotalCount,
    IReadOnlyList<GlobalSearchGroupDto> Groups);
