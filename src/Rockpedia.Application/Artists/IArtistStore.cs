using Rockpedia.Domain.Catalog;

namespace Rockpedia.Application.Artists;

/// <summary>Persistence port for Artist use cases. Implemented with EF Core.</summary>
public interface IArtistStore
{
    Task<Artist?> FindByIdAsync(Guid artistId, bool includeDeleted, CancellationToken cancellationToken);

    void Add(Artist artist);

    Task<(IReadOnlyList<Artist> Items, int TotalCount)> SearchAsync(
        string? searchTerm,
        bool includeUnpublished,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}
