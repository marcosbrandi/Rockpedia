using Rockpedia.Application.Common;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.Artists;

/// <summary>
/// Artist read use cases. Visibility follows P2-14: the public sees only
/// Published records; an Admin also sees Draft and Archived. Soft-deleted
/// records are never returned here.
/// </summary>
public sealed class ArtistQueryHandlers(IArtistStore artistStore)
{
    public const int MaxPageSize = 100;

    public async Task<UseCaseResult<ArtistResult>> HandleAsync(
        GetArtistQuery query,
        CancellationToken cancellationToken)
    {
        var artist = await artistStore.FindByIdAsync(
            query.ArtistId, includeDeleted: true, cancellationToken);
        if (artist is null)
        {
            return UseCaseResult<ArtistResult>.NotFound("Artist not found.");
        }

        if (artist.MergedIntoId is not null)
        {
            // P1-C redirect: the payload names the survivor; visibility
            // inherits the survivor (P2-18).
            var redirect = await CatalogUseCaseSupport.ResolveMergeRedirectAsync(
                artist,
                candidate => candidate.MergedIntoId,
                id => artistStore.FindByIdAsync(id, includeDeleted: true, cancellationToken),
                cancellationToken);
            if (redirect is null || redirect.Value.Survivor.IsDeleted ||
                (query.Actor?.IsAdmin != true &&
                 redirect.Value.Survivor.Status != CatalogStatus.Published))
            {
                return UseCaseResult<ArtistResult>.NotFound("Artist not found.");
            }

            return UseCaseResult<ArtistResult>.Success(
                ArtistResult.From(artist) with
                {
                    MergedIntoId = redirect.Value.SurvivorId,
                });
        }

        if (artist.IsDeleted ||
            (query.Actor?.IsAdmin != true && artist.Status != CatalogStatus.Published))
        {
            // Same response as a non-existent record: unpublished catalog
            // records cannot be probed by id.
            return UseCaseResult<ArtistResult>.NotFound("Artist not found.");
        }

        return UseCaseResult<ArtistResult>.Success(ArtistResult.From(artist));
    }

    public async Task<UseCaseResult<SearchArtistsResult>> HandleAsync(
        SearchArtistsQuery query,
        CancellationToken cancellationToken)
    {
        if (query.Page < 1)
        {
            return UseCaseResult<SearchArtistsResult>.ValidationFailed(
                "Page must be at least 1.");
        }

        if (query.PageSize is < 1 or > MaxPageSize)
        {
            return UseCaseResult<SearchArtistsResult>.ValidationFailed(
                $"Page size must be between 1 and {MaxPageSize}.");
        }

        var (items, totalCount) = await artistStore.SearchAsync(
            string.IsNullOrWhiteSpace(query.SearchTerm) ? null : query.SearchTerm.Trim(),
            includeUnpublished: query.Actor?.IsAdmin == true,
            query.Page,
            query.PageSize,
            cancellationToken);

        return UseCaseResult<SearchArtistsResult>.Success(new SearchArtistsResult(
            items.Select(ArtistResult.From).ToList(),
            query.Page,
            query.PageSize,
            totalCount));
    }
}
