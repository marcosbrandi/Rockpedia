using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Community;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Community;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

public sealed class CommunityReportStore(CatalogDbContext dbContext) : ICommunityReportStore
{
    public Task<bool> ReporterExistsAsync(Guid reporterUserId, CancellationToken cancellationToken) =>
        dbContext.Users.AnyAsync(x => x.Id == reporterUserId && !x.IsDeleted, cancellationToken);

    public Task<Comment?> FindReportableCommentAsync(Guid commentId, CancellationToken cancellationToken) =>
        dbContext.Comments.FirstOrDefaultAsync(
            x => x.Id == commentId && !x.IsDeleted && x.ModerationState == CommentModerationState.Visible,
            cancellationToken);

    public Task<bool> IsReportableCatalogTargetAsync(
        CatalogReportTargetType targetType, Guid targetId, CancellationToken cancellationToken) =>
        targetType switch
        {
            CatalogReportTargetType.Artist => dbContext.Artists.AnyAsync(
                x => x.Id == targetId && !x.IsDeleted && !x.IsMerged && x.Status == CatalogStatus.Published,
                cancellationToken),
            CatalogReportTargetType.Person => dbContext.Persons.AnyAsync(
                x => x.Id == targetId && !x.IsDeleted && !x.IsMerged && x.Status == CatalogStatus.Published,
                cancellationToken),
            CatalogReportTargetType.Title => dbContext.Titles.AnyAsync(
                x => x.Id == targetId && !x.IsDeleted && !x.IsMerged && x.Status == CatalogStatus.Published,
                cancellationToken),
            CatalogReportTargetType.Song => dbContext.Songs.AnyAsync(
                x => x.Id == targetId && !x.IsDeleted && !x.IsMerged && x.Status == CatalogStatus.Published,
                cancellationToken),
            CatalogReportTargetType.LineUp => dbContext.LineUps.AnyAsync(
                x => x.Id == targetId && !x.IsDeleted && x.Status == CatalogStatus.Published &&
                     dbContext.Artists.Any(a => a.Id == x.ArtistId && !a.IsDeleted && a.Status == CatalogStatus.Published),
                cancellationToken),
            CatalogReportTargetType.LineUpMember => dbContext.LineUpMembers.AnyAsync(
                x => x.Id == targetId && !x.IsDeleted &&
                     dbContext.LineUps.Any(l => l.Id == x.LineUpId && !l.IsDeleted &&
                         l.Status == CatalogStatus.Published &&
                         dbContext.Artists.Any(a => a.Id == l.ArtistId && !a.IsDeleted && a.Status == CatalogStatus.Published)) &&
                     dbContext.Persons.Any(p => p.Id == x.PersonId && !p.IsDeleted &&
                         !p.IsMerged && p.Status == CatalogStatus.Published),
                cancellationToken),
            CatalogReportTargetType.TitleCredit => dbContext.TitleCredits.AnyAsync(
                x => x.Id == targetId && !x.IsDeleted &&
                     dbContext.Titles.Any(t => t.Id == x.TitleId && !t.IsDeleted && t.Status == CatalogStatus.Published) &&
                     dbContext.Persons.Any(p => p.Id == x.PersonId && !p.IsDeleted &&
                         !p.IsMerged && p.Status == CatalogStatus.Published),
                cancellationToken),
            CatalogReportTargetType.SongCredit => dbContext.SongCredits.AnyAsync(
                x => x.Id == targetId && !x.IsDeleted &&
                     dbContext.Songs.Any(s => s.Id == x.SongId && !s.IsDeleted && s.Status == CatalogStatus.Published) &&
                     dbContext.Persons.Any(p => p.Id == x.PersonId && !p.IsDeleted &&
                         !p.IsMerged && p.Status == CatalogStatus.Published),
                cancellationToken),
            CatalogReportTargetType.Release => dbContext.Releases.AnyAsync(
                x => x.Id == targetId && !x.IsDeleted && x.Status == CatalogStatus.Published,
                cancellationToken),
            CatalogReportTargetType.ReleaseMedium => dbContext.ReleaseMedia.AnyAsync(
                x => x.Id == targetId && !x.IsDeleted &&
                     dbContext.Releases.Any(r => r.Id == x.ReleaseId && !r.IsDeleted && r.Status == CatalogStatus.Published),
                cancellationToken),
            CatalogReportTargetType.Track => dbContext.Tracks.AnyAsync(
                x => x.Id == targetId && !x.IsDeleted &&
                     dbContext.Releases.Any(r => r.Id == x.ReleaseId && !r.IsDeleted && r.Status == CatalogStatus.Published) &&
                     dbContext.Titles.Any(t => t.Id == x.TitleId && !t.IsDeleted && t.Status == CatalogStatus.Published) &&
                     dbContext.RecordingVersions.Any(v => v.Id == x.RecordingVersionId && !v.IsDeleted &&
                         dbContext.Recordings.Any(r => r.Id == v.RecordingId && !r.IsDeleted &&
                             r.Status == CatalogStatus.Published &&
                             dbContext.Songs.Any(song => song.Id == r.SongId && !song.IsDeleted &&
                                 song.Status == CatalogStatus.Published))),
                cancellationToken),
            CatalogReportTargetType.Recording => dbContext.Recordings.AnyAsync(
                x => x.Id == targetId && !x.IsDeleted && x.Status == CatalogStatus.Published &&
                     dbContext.Songs.Any(s => s.Id == x.SongId && !s.IsDeleted && s.Status == CatalogStatus.Published),
                cancellationToken),
            CatalogReportTargetType.RecordingVersion => dbContext.RecordingVersions.AnyAsync(
                x => x.Id == targetId && !x.IsDeleted &&
                     dbContext.Recordings.Any(r => r.Id == x.RecordingId && !r.IsDeleted &&
                         r.Status == CatalogStatus.Published &&
                         dbContext.Songs.Any(s => s.Id == r.SongId && !s.IsDeleted && s.Status == CatalogStatus.Published)),
                cancellationToken),
            _ => Task.FromResult(false),
        };

    public void AddCommentReport(CommentReport report) => dbContext.CommentReports.Add(report);

    public void AddCatalogInformationReport(CatalogInformationReport report) =>
        dbContext.CatalogInformationReports.Add(report);

    public Task<CommentReport?> FindCommentReportForReporterAsync(
        Guid reportId, Guid reporterUserId, CancellationToken cancellationToken) =>
        dbContext.CommentReports.FirstOrDefaultAsync(
            x => x.Id == reportId && x.ReporterUserId == reporterUserId, cancellationToken);

    public Task<CatalogInformationReport?> FindCatalogReportForReporterAsync(
        Guid reportId, Guid reporterUserId, CancellationToken cancellationToken) =>
        dbContext.CatalogInformationReports.FirstOrDefaultAsync(
            x => x.Id == reportId && x.ReporterUserId == reporterUserId, cancellationToken);

    public async Task<IReadOnlyList<CommentReport>> ListCommentReportsForReporterAsync(
        Guid reporterUserId, CancellationToken cancellationToken) =>
        await dbContext.CommentReports.AsNoTracking()
            .Where(x => x.ReporterUserId == reporterUserId)
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CatalogInformationReport>> ListCatalogReportsForReporterAsync(
        Guid reporterUserId, CancellationToken cancellationToken) =>
        await dbContext.CatalogInformationReports.AsNoTracking()
            .Where(x => x.ReporterUserId == reporterUserId)
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);
}
