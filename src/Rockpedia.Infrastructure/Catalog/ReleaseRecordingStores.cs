using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Releases;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

public sealed class RecordingStore(CatalogDbContext dbContext) : IRecordingStore
{
    public Task<Recording?> FindByIdAsync(
        Guid recordingId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.Recordings.FirstOrDefaultAsync(
            recording => recording.Id == recordingId &&
                         (includeDeleted || !recording.IsDeleted),
            cancellationToken);

    public void Add(Recording recording) => dbContext.Recordings.Add(recording);

    public async Task<IReadOnlyList<Recording>> ListBySongAsync(
        Guid songId, bool includeUnpublished, CancellationToken cancellationToken)
    {
        var query = dbContext.Recordings.AsNoTracking()
            .Where(recording => recording.SongId == songId && !recording.IsDeleted);
        if (!includeUnpublished)
        {
            query = query.Where(
                recording => recording.Status == CatalogStatus.Published);
        }

        return await query
            .OrderBy(recording => recording.CreatedAt)
            .ThenBy(recording => recording.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<RecordingArtist?> FindArtistAsync(
        Guid recordingId, Guid artistId, CancellationToken cancellationToken) =>
        dbContext.RecordingArtists.FirstOrDefaultAsync(
            artist => artist.RecordingId == recordingId && artist.ArtistId == artistId,
            cancellationToken);

    public void AddArtist(RecordingArtist recordingArtist) =>
        dbContext.RecordingArtists.Add(recordingArtist);

    public void RemoveArtist(RecordingArtist recordingArtist) =>
        dbContext.RecordingArtists.Remove(recordingArtist);

    public async Task<IReadOnlyList<RecordingArtist>> ListArtistsAsync(
        Guid recordingId, CancellationToken cancellationToken) =>
        await dbContext.RecordingArtists.AsNoTracking()
            .Where(artist => artist.RecordingId == recordingId)
            .OrderBy(artist => artist.DisplayPosition ?? int.MaxValue)
            .ThenBy(artist => artist.CreatedAt)
            .ThenBy(artist => artist.Id)
            .ToListAsync(cancellationToken);

    public Task<RecordingVersion?> FindVersionByIdAsync(
        Guid versionId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.RecordingVersions.FirstOrDefaultAsync(
            version => version.Id == versionId &&
                       (includeDeleted || !version.IsDeleted),
            cancellationToken);

    public void AddVersion(RecordingVersion version) =>
        dbContext.RecordingVersions.Add(version);

    public async Task<IReadOnlyList<RecordingVersion>> ListVersionsAsync(
        Guid recordingId, bool includeDeleted, CancellationToken cancellationToken) =>
        await dbContext.RecordingVersions
            .Where(version => version.RecordingId == recordingId &&
                              (includeDeleted || !version.IsDeleted))
            .OrderByDescending(version => version.IsDefault)
            .ThenBy(version => version.CreatedAt)
            .ThenBy(version => version.Id)
            .ToListAsync(cancellationToken);

    public Task<RecordingCredit?> FindCreditByIdAsync(
        Guid creditId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.RecordingCredits.FirstOrDefaultAsync(
            credit => credit.Id == creditId &&
                      (includeDeleted || !credit.IsDeleted),
            cancellationToken);

    public void AddCredit(RecordingCredit credit) =>
        dbContext.RecordingCredits.Add(credit);

    public async Task<IReadOnlyList<RecordingCredit>> ListCreditsAsync(
        Guid recordingId, CancellationToken cancellationToken) =>
        await dbContext.RecordingCredits.AsNoTracking()
            .Where(credit => credit.RecordingId == recordingId && !credit.IsDeleted)
            .OrderBy(credit => credit.DisplayOrder ?? int.MaxValue)
            .ThenBy(credit => credit.CreatedAt)
            .ThenBy(credit => credit.Id)
            .ToListAsync(cancellationToken);
}

public sealed class ReleaseStore(CatalogDbContext dbContext) : IReleaseStore
{
    public Task<Release?> FindByIdAsync(
        Guid releaseId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.Releases.FirstOrDefaultAsync(
            release => release.Id == releaseId &&
                       (includeDeleted || !release.IsDeleted),
            cancellationToken);

    public void Add(Release release) => dbContext.Releases.Add(release);

    public async Task<(IReadOnlyList<Release> Items, int TotalCount)> SearchAsync(
        string? searchTerm, bool includeUnpublished, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Releases.AsNoTracking()
            .Where(release => !release.IsDeleted);
        if (!includeUnpublished)
        {
            query = query.Where(release => release.Status == CatalogStatus.Published);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(release =>
                release.EditionName != null &&
                release.EditionName.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(release => release.EditionName)
            .ThenBy(release => release.CreatedAt)
            .ThenBy(release => release.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    public Task<ReleaseTitle?> FindTitleAsync(
        Guid releaseId, Guid titleId, CancellationToken cancellationToken) =>
        dbContext.ReleaseTitles.FirstOrDefaultAsync(
            title => title.ReleaseId == releaseId && title.TitleId == titleId,
            cancellationToken);

    public void AddTitle(ReleaseTitle releaseTitle) =>
        dbContext.ReleaseTitles.Add(releaseTitle);

    public void RemoveTitle(ReleaseTitle releaseTitle) =>
        dbContext.ReleaseTitles.Remove(releaseTitle);

    public async Task<IReadOnlyList<ReleaseTitle>> ListTitlesAsync(
        Guid releaseId, CancellationToken cancellationToken) =>
        await dbContext.ReleaseTitles.AsNoTracking()
            .Where(title => title.ReleaseId == releaseId)
            .OrderBy(title => title.DisplayPosition ?? int.MaxValue)
            .ThenBy(title => title.CreatedAt)
            .ThenBy(title => title.Id)
            .ToListAsync(cancellationToken);

    public Task<ReleaseFormat?> FindFormatByIdAsync(
        Guid formatId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.ReleaseFormats.FirstOrDefaultAsync(
            format => format.Id == formatId &&
                      (includeDeleted || !format.IsDeleted),
            cancellationToken);

    public Task<ReleaseFormat?> FindLiveFormatByCodeAsync(
        string code, CancellationToken cancellationToken) =>
        dbContext.ReleaseFormats.AsNoTracking().FirstOrDefaultAsync(
            format => format.Code == code && !format.IsDeleted, cancellationToken);

    public void AddFormat(ReleaseFormat format) => dbContext.ReleaseFormats.Add(format);

    public async Task<IReadOnlyList<ReleaseFormat>> ListFormatsAsync(
        bool includeInactive, CancellationToken cancellationToken, bool includeDeleted = false)
    {
        var query = dbContext.ReleaseFormats.AsNoTracking();
        if (!includeDeleted) query = query.Where(format => !format.IsDeleted);
        if (!includeInactive)
        {
            query = query.Where(format => format.IsActive);
        }

        return await query
            .OrderBy(format => format.DisplayOrder)
            .ThenBy(format => format.Name)
            .ThenBy(format => format.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<ReleaseMedium?> FindMediumByIdAsync(
        Guid mediumId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.ReleaseMedia.FirstOrDefaultAsync(
            medium => medium.Id == mediumId &&
                      (includeDeleted || !medium.IsDeleted),
            cancellationToken);

    public void AddMedium(ReleaseMedium medium) => dbContext.ReleaseMedia.Add(medium);

    public async Task<IReadOnlyList<ReleaseMedium>> ListMediaAsync(
        Guid releaseId, bool includeDeleted, CancellationToken cancellationToken) =>
        await dbContext.ReleaseMedia
            .Where(medium => medium.ReleaseId == releaseId &&
                             (includeDeleted || !medium.IsDeleted))
            .OrderBy(medium => medium.Position)
            .ThenBy(medium => medium.Id)
            .ToListAsync(cancellationToken);

    public Task<Track?> FindTrackByIdAsync(
        Guid trackId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.Tracks.FirstOrDefaultAsync(
            track => track.Id == trackId && (includeDeleted || !track.IsDeleted),
            cancellationToken);

    public void AddTrack(Track track) => dbContext.Tracks.Add(track);

    public async Task<IReadOnlyList<Track>> ListTracksByMediumAsync(
        Guid mediumId, bool includeDeleted, CancellationToken cancellationToken) =>
        await dbContext.Tracks
            .Where(track => track.ReleaseMediumId == mediumId &&
                            (includeDeleted || !track.IsDeleted))
            .OrderBy(track => track.Position)
            .ThenBy(track => track.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TrackReadRow>> ListTrackReadRowsAsync(
        Guid mediumId, bool includeUnpublished, CancellationToken cancellationToken)
    {
        var query =
            from track in dbContext.Tracks.AsNoTracking()
            join version in dbContext.RecordingVersions.AsNoTracking()
                on track.RecordingVersionId equals version.Id
            join recording in dbContext.Recordings.AsNoTracking()
                on version.RecordingId equals recording.Id
            join title in dbContext.Titles.AsNoTracking()
                on track.TitleId equals title.Id
            where track.ReleaseMediumId == mediumId
                  && !track.IsDeleted
                  && !version.IsDeleted
                  && !recording.IsDeleted
                  && !title.IsDeleted
            select new
            {
                Track = track,
                Version = version,
                Recording = recording,
                Title = title,
            };

        if (!includeUnpublished)
        {
            query = query.Where(item =>
                item.Recording.Status == CatalogStatus.Published
                && item.Title.Status == CatalogStatus.Published);
        }

        return await query
            .OrderBy(item => item.Track.Position)
            .ThenBy(item => item.Track.Id)
            .Select(item => new TrackReadRow(
                item.Track, item.Version, item.Recording))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TrackArtistReadRow>> ListTrackArtistReadRowsAsync(
        IReadOnlyCollection<Guid> trackIds,
        bool includeUnpublished,
        CancellationToken cancellationToken)
    {
        if (trackIds.Count == 0)
        {
            return [];
        }

        var query =
            from association in dbContext.TrackArtists.AsNoTracking()
            join artist in dbContext.Artists.AsNoTracking()
                on association.ArtistId equals artist.Id
            where trackIds.Contains(association.TrackId) && !artist.IsDeleted
            select new { Association = association, Artist = artist };

        if (!includeUnpublished)
        {
            query = query.Where(item =>
                item.Artist.Status == CatalogStatus.Published);
        }

        return await query
            .OrderBy(item => item.Association.DisplayPosition ?? int.MaxValue)
            .ThenBy(item => item.Association.CreatedAt)
            .ThenBy(item => item.Association.Id)
            .Select(item => new TrackArtistReadRow(
                item.Association, item.Artist))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Track>> ListTracksByReleaseAsync(
        Guid releaseId, CancellationToken cancellationToken) =>
        await dbContext.Tracks.AsNoTracking()
            .Where(track => track.ReleaseId == releaseId && !track.IsDeleted)
            .OrderBy(track => track.ReleaseMediumId)
            .ThenBy(track => track.Position)
            .ThenBy(track => track.Id)
            .ToListAsync(cancellationToken);

    public Task<TrackArtist?> FindTrackArtistAsync(
        Guid trackId, Guid artistId, CancellationToken cancellationToken) =>
        dbContext.TrackArtists.FirstOrDefaultAsync(
            artist => artist.TrackId == trackId && artist.ArtistId == artistId,
            cancellationToken);

    public void AddTrackArtist(TrackArtist trackArtist) =>
        dbContext.TrackArtists.Add(trackArtist);

    public void RemoveTrackArtist(TrackArtist trackArtist) =>
        dbContext.TrackArtists.Remove(trackArtist);

    public async Task<IReadOnlyList<TrackArtist>> ListTrackArtistsAsync(
        IReadOnlyCollection<Guid> trackIds, CancellationToken cancellationToken) =>
        await dbContext.TrackArtists.AsNoTracking()
            .Where(artist => trackIds.Contains(artist.TrackId))
            .OrderBy(artist => artist.DisplayPosition ?? int.MaxValue)
            .ThenBy(artist => artist.CreatedAt)
            .ThenBy(artist => artist.Id)
            .ToListAsync(cancellationToken);
}
