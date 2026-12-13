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
        var query = dbContext.CatalogImages
            .Where(image => !image.IsDeleted);
        query = ownerType switch
        {
            ImageOwnerType.Title =>
                query.Where(image => image.TitleId == ownerId),
            ImageOwnerType.Artist =>
                query.Where(image => image.ArtistId == ownerId),
            ImageOwnerType.Person =>
                query.Where(image => image.PersonId == ownerId),
            _ => throw new DomainException(
                $"Unknown image owner type '{ownerType}'."),
        };
        return await query.FirstOrDefaultAsync(cancellationToken);
    }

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
