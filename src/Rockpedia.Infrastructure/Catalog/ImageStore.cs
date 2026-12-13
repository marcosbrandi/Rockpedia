using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Images;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

public sealed class ImageStore(CatalogDbContext dbContext) : IImageStore
{
    public async Task<CatalogImage?> FindLiveByOwnerAsync(
        ImageOwnerType ownerType, Guid ownerId,
        CancellationToken cancellationToken)
    {
        var gallery = await ListLiveByOwnerAsync(
            ownerType, ownerId, cancellationToken);
        return gallery.FirstOrDefault(image => image.IsPrimary) ??
               gallery.FirstOrDefault();
    }

    public async Task<IReadOnlyList<CatalogImage>> ListLiveByOwnerAsync(
        ImageOwnerType ownerType, Guid ownerId,
        CancellationToken cancellationToken)
    {
        var query = OwnerQuery(ownerType, ownerId)
            .Where(image => !image.IsDeleted)
            .OrderBy(image => image.Position)
            .ThenBy(image => image.UploadedAt)
            .ThenBy(image => image.Id);
        return await query.ToListAsync(cancellationToken);
    }

    public async Task<CatalogImage?> FindLiveByIdAsync(
        ImageOwnerType ownerType, Guid ownerId, Guid imageId,
        CancellationToken cancellationToken) =>
        await OwnerQuery(ownerType, ownerId)
            .FirstOrDefaultAsync(
                image => image.Id == imageId && !image.IsDeleted,
                cancellationToken);

    private IQueryable<CatalogImage> OwnerQuery(
        ImageOwnerType ownerType, Guid ownerId) =>
        ownerType switch
        {
            ImageOwnerType.Title => dbContext.CatalogImages
                .Where(image => image.TitleId == ownerId),
            ImageOwnerType.Artist => dbContext.CatalogImages
                .Where(image => image.ArtistId == ownerId),
            ImageOwnerType.Person => dbContext.CatalogImages
                .Where(image => image.PersonId == ownerId),
            _ => throw new DomainException(
                $"Unknown image owner type '{ownerType}'."),
        };

    public void AddImage(CatalogImage image) =>
        dbContext.CatalogImages.Add(image);

    public async Task<bool> OwnerIsVisibleAsync(
        ImageOwnerType ownerType, Guid ownerId, bool isAdmin,
        CancellationToken cancellationToken) =>
        ownerType switch
        {
            ImageOwnerType.Title => await dbContext.Titles.AsNoTracking()
                .AnyAsync(title => title.Id == ownerId && !title.IsDeleted &&
                    (isAdmin || title.Status == CatalogStatus.Published),
                    cancellationToken),
            ImageOwnerType.Artist => await dbContext.Artists.AsNoTracking()
                .AnyAsync(artist => artist.Id == ownerId && !artist.IsDeleted &&
                    (isAdmin || artist.Status == CatalogStatus.Published),
                    cancellationToken),
            ImageOwnerType.Person => await dbContext.Persons.AsNoTracking()
                .AnyAsync(person => person.Id == ownerId && !person.IsDeleted &&
                    (isAdmin || person.Status == CatalogStatus.Published),
                    cancellationToken),
            _ => throw new DomainException(
                $"Unknown image owner type '{ownerType}'."),
        };
}
