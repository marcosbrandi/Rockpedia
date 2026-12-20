using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.CatalogReferences;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

public sealed class CatalogReferenceStore(CatalogDbContext db) : ICatalogReferenceStore
{
    public async Task<CatalogReferenceRow?> FindAsync(Guid id, bool includeDeleted, CancellationToken ct)
    {
        var query = db.CatalogReferences.AsQueryable();
        if (!includeDeleted) query = query.Where(x => !x.IsDeleted);
        return await (from reference in query
            join source in db.Sources on reference.SourceId equals source.Id
            where reference.Id == id
            select new CatalogReferenceRow(reference, source)).FirstOrDefaultAsync(ct);
    }

    public async Task<CatalogReferenceRow?> FindBySourceAndTargetAsync(
        Guid sourceId, string targetType, Guid targetId, bool includeDeleted, CancellationToken ct)
    {
        var query = db.CatalogReferences.AsQueryable();
        if (!includeDeleted) query = query.Where(x => !x.IsDeleted);
        query = ApplyTarget(query, targetType, targetId);
        return await (from reference in query
            join source in db.Sources on reference.SourceId equals source.Id
            where reference.SourceId == sourceId
            select new CatalogReferenceRow(reference, source)).FirstOrDefaultAsync(ct);
    }

    public void Add(CatalogReference reference) => db.CatalogReferences.Add(reference);

    public async Task<IReadOnlyList<CatalogReferenceRow>> ListByTargetAsync(
        string targetType, Guid targetId, bool includeDeleted, bool isAdmin, CancellationToken ct)
    {
        var query = db.CatalogReferences.AsNoTracking();
        if (!includeDeleted) query = query.Where(x => !x.IsDeleted);
        query = ApplyTarget(query, targetType, targetId);
        var rows = await (from reference in query
            join source in db.Sources.AsNoTracking() on reference.SourceId equals source.Id
            where (!source.IsDeleted || (isAdmin && includeDeleted)) && (isAdmin || source.IsActive)
            orderby source.Title, reference.CreatedAt, reference.Id
            select new CatalogReferenceRow(reference, source)).ToListAsync(ct);
        return rows;
    }

    public async Task<bool> TargetIsVisibleAsync(string targetType, Guid targetId, bool isAdmin, CancellationToken ct)
    {
        var kind = targetType.Trim().ToLowerInvariant();
        return kind switch
        {
            "artist" => await db.Artists.AsNoTracking().AnyAsync(x => x.Id == targetId && !x.IsDeleted &&
                (isAdmin || x.Status == CatalogStatus.Published), ct),
            "person" => await db.Persons.AsNoTracking().AnyAsync(x => x.Id == targetId && !x.IsDeleted &&
                (isAdmin || x.Status == CatalogStatus.Published), ct),
            "title" => await db.Titles.AsNoTracking().AnyAsync(x => x.Id == targetId && !x.IsDeleted &&
                (isAdmin || x.Status == CatalogStatus.Published), ct),
            "song" => await db.Songs.AsNoTracking().AnyAsync(x => x.Id == targetId && !x.IsDeleted &&
                (isAdmin || x.Status == CatalogStatus.Published), ct),
            _ => false
        };
    }

    public Task<Source?> FindSourceAsync(Guid sourceId, CancellationToken ct) =>
        db.Sources.FirstOrDefaultAsync(x => x.Id == sourceId && !x.IsDeleted, ct);

    private static IQueryable<CatalogReference> ApplyTarget(
        IQueryable<CatalogReference> query, string targetType, Guid targetId) =>
        targetType.Trim().ToLowerInvariant() switch
        {
            "artist" => query.Where(x => x.ArtistId == targetId),
            "person" => query.Where(x => x.PersonId == targetId),
            "title" => query.Where(x => x.TitleId == targetId),
            "song" => query.Where(x => x.SongId == targetId),
            _ => query.Where(_ => false)
        };
}
