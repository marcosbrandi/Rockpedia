using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Merge;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

/// <summary>
/// Loads every table that can reference a mergeable record, tracked, so
/// the merge plan applies inside the catalog unit of work transaction.
/// See <see cref="MergeWorkspace"/> for the FK inventory.
/// </summary>
public sealed class MergeStore(CatalogDbContext dbContext) : IMergeStore
{
    public async Task<MergeWorkspace> LoadWorkspaceAsync(
        CancellationToken cancellationToken) => new()
    {
        Artists = await dbContext.Artists.ToListAsync(cancellationToken),
        Persons = await dbContext.Persons.ToListAsync(cancellationToken),
        Titles = await dbContext.Titles.ToListAsync(cancellationToken),
        Songs = await dbContext.Songs.ToListAsync(cancellationToken),
        LineUps = await dbContext.LineUps.ToListAsync(cancellationToken),
        LineUpMembers = await dbContext.LineUpMembers.ToListAsync(cancellationToken),
        LineUpMemberRoles =
            await dbContext.LineUpMemberRoles.ToListAsync(cancellationToken),
        TitleCredits = await dbContext.TitleCredits.ToListAsync(cancellationToken),
        SongCredits = await dbContext.SongCredits.ToListAsync(cancellationToken),
        RecordingCredits =
            await dbContext.RecordingCredits.ToListAsync(cancellationToken),
        PersonActivityPeriods =
            await dbContext.PersonActivityPeriods.ToListAsync(cancellationToken),
        PersonDefaultRoles =
            await dbContext.PersonDefaultRoles.ToListAsync(cancellationToken),
        PersonAliases = await dbContext.PersonAliases.ToListAsync(cancellationToken),
        ArtistAliases = await dbContext.ArtistAliases.ToListAsync(cancellationToken),
        TitleGenres = await dbContext.TitleGenres.ToListAsync(cancellationToken),
        SongGenres = await dbContext.SongGenres.ToListAsync(cancellationToken),
        TitleSongs = await dbContext.TitleSongs.ToListAsync(cancellationToken),
        Recordings = await dbContext.Recordings.ToListAsync(cancellationToken),
        RecordingArtists =
            await dbContext.RecordingArtists.ToListAsync(cancellationToken),
        ReleaseTitles = await dbContext.ReleaseTitles.ToListAsync(cancellationToken),
        Tracks = await dbContext.Tracks.ToListAsync(cancellationToken),
        TrackArtists = await dbContext.TrackArtists.ToListAsync(cancellationToken),
        TitleRatings = await dbContext.TitleRatings.ToListAsync(cancellationToken),
        SongRatings = await dbContext.SongRatings.ToListAsync(cancellationToken),
        CollectionItems =
            await dbContext.CollectionItems.ToListAsync(cancellationToken),
        Comments = await dbContext.Comments.ToListAsync(cancellationToken),
        CatalogImages = await dbContext.CatalogImages.ToListAsync(cancellationToken),
        Evidence = await dbContext.Evidence.ToListAsync(cancellationToken),
        Remove = entity => dbContext.Remove(entity),
        Add = entity => dbContext.Add(entity),
    };
}
