using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Community;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Community;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

public sealed class CommunityReportStore(CatalogDbContext dbContext) : ICommunityReportStore, ICommunityReportReviewStore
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
                x => x.Id == targetId && !x.IsDeleted && x.MergedIntoId == null && x.Status == CatalogStatus.Published,
                cancellationToken),
            CatalogReportTargetType.Person => dbContext.Persons.AnyAsync(
                x => x.Id == targetId && !x.IsDeleted && x.MergedIntoId == null && x.Status == CatalogStatus.Published,
                cancellationToken),
            CatalogReportTargetType.Title => dbContext.Titles.AnyAsync(
                x => x.Id == targetId && !x.IsDeleted && x.MergedIntoId == null && x.Status == CatalogStatus.Published,
                cancellationToken),
            CatalogReportTargetType.Song => dbContext.Songs.AnyAsync(
                x => x.Id == targetId && !x.IsDeleted && x.MergedIntoId == null && x.Status == CatalogStatus.Published,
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
                         p.MergedIntoId == null && p.Status == CatalogStatus.Published),
                cancellationToken),
            CatalogReportTargetType.TitleCredit => dbContext.TitleCredits.AnyAsync(
                x => x.Id == targetId && !x.IsDeleted &&
                     dbContext.Titles.Any(t => t.Id == x.TitleId && !t.IsDeleted && t.Status == CatalogStatus.Published) &&
                     dbContext.Persons.Any(p => p.Id == x.PersonId && !p.IsDeleted &&
                         p.MergedIntoId == null && p.Status == CatalogStatus.Published),
                cancellationToken),
            CatalogReportTargetType.SongCredit => dbContext.SongCredits.AnyAsync(
                x => x.Id == targetId && !x.IsDeleted &&
                     dbContext.Songs.Any(s => s.Id == x.SongId && !s.IsDeleted && s.Status == CatalogStatus.Published) &&
                     dbContext.Persons.Any(p => p.Id == x.PersonId && !p.IsDeleted &&
                         p.MergedIntoId == null && p.Status == CatalogStatus.Published),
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

    public async Task<CommunityReportPageRows<CommentReport>> ListCommentReportsForReporterPageAsync(
        Guid reporterUserId, DateTimeOffset? cursorCreatedAt, Guid? cursorId,
        int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.CommentReports.AsNoTracking()
            .Where(x => x.ReporterUserId == reporterUserId);
        if (cursorCreatedAt.HasValue && cursorId.HasValue)
        {
            var timestamp = cursorCreatedAt.Value;
            var id = cursorId.Value;
            query = query.Where(x => x.CreatedAt < timestamp ||
                (x.CreatedAt == timestamp && x.Id.CompareTo(id) < 0));
        }

        var rows = await query.OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id).Take(pageSize + 1)
            .ToListAsync(cancellationToken);
        var hasMore = rows.Count > pageSize;
        if (hasMore) rows.RemoveAt(rows.Count - 1);
        return new CommunityReportPageRows<CommentReport>(rows, hasMore);
    }

    public async Task<CommunityReportPageRows<CatalogInformationReport>> ListCatalogReportsForReporterPageAsync(
        Guid reporterUserId, DateTimeOffset? cursorCreatedAt, Guid? cursorId,
        int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.CatalogInformationReports.AsNoTracking()
            .Where(x => x.ReporterUserId == reporterUserId);
        if (cursorCreatedAt.HasValue && cursorId.HasValue)
        {
            var timestamp = cursorCreatedAt.Value;
            var id = cursorId.Value;
            query = query.Where(x => x.CreatedAt < timestamp ||
                (x.CreatedAt == timestamp && x.Id.CompareTo(id) < 0));
        }

        var rows = await query.OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id).Take(pageSize + 1)
            .ToListAsync(cancellationToken);
        var hasMore = rows.Count > pageSize;
        if (hasMore) rows.RemoveAt(rows.Count - 1);
        return new CommunityReportPageRows<CatalogInformationReport>(rows, hasMore);
    }

    public Task<CommentReport?> FindCommentReportForReviewAsync(
        Guid reportId, CancellationToken cancellationToken) =>
        dbContext.CommentReports.FirstOrDefaultAsync(x => x.Id == reportId, cancellationToken);

    public Task<CatalogInformationReport?> FindCatalogReportForReviewAsync(
        Guid reportId, CancellationToken cancellationToken) =>
        dbContext.CatalogInformationReports.FirstOrDefaultAsync(x => x.Id == reportId, cancellationToken);

    public Task<Comment?> FindCommentForModerationAsync(
        Guid commentId, CancellationToken cancellationToken) =>
        dbContext.Comments.FirstOrDefaultAsync(x => x.Id == commentId, cancellationToken);

    public async Task<CommunityReportPageRows<CommentReport>> ListCommentReportsForReviewPageAsync(
        CommentReportStatus? status, bool reconsiderationOnly, DateTimeOffset? cursorCreatedAt,
        Guid? cursorId, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.CommentReports.AsNoTracking().AsQueryable();
        if (status is not null) query = query.Where(x => x.Status == status);
        else query = query.Where(x => x.Status == CommentReportStatus.Submitted || x.Status == CommentReportStatus.UnderReview);
        if (reconsiderationOnly) query = query.Where(x => x.ReconsiderationRequestedAt != null);
        if (cursorCreatedAt.HasValue && cursorId.HasValue)
            query = query.Where(x => x.CreatedAt > cursorCreatedAt.Value || (x.CreatedAt == cursorCreatedAt.Value && x.Id.CompareTo(cursorId.Value) > 0));
        var rows = await query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).Take(pageSize + 1).ToListAsync(cancellationToken);
        return new CommunityReportPageRows<CommentReport>(rows.Take(pageSize).ToArray(), rows.Count > pageSize);
    }

    public async Task<CommunityReportPageRows<CatalogInformationReport>> ListCatalogReportsForReviewPageAsync(
        CatalogInformationReportStatus? status, CatalogReportTargetType? targetType,
        bool reconsiderationOnly, DateTimeOffset? cursorCreatedAt, Guid? cursorId,
        int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.CatalogInformationReports.AsNoTracking().AsQueryable();
        if (status is not null) query = query.Where(x => x.Status == status);
        else query = query.Where(x => x.Status == CatalogInformationReportStatus.Submitted || x.Status == CatalogInformationReportStatus.UnderReview || x.Status == CatalogInformationReportStatus.AcceptedForCorrection);
        if (reconsiderationOnly) query = query.Where(x => x.ReconsiderationRequestedAt != null);
        if (targetType is not null)
            query = targetType.Value switch
            {
                CatalogReportTargetType.Artist => query.Where(x => x.ArtistId != null),
                CatalogReportTargetType.Person => query.Where(x => x.PersonId != null),
                CatalogReportTargetType.Title => query.Where(x => x.TitleId != null),
                CatalogReportTargetType.Song => query.Where(x => x.SongId != null),
                CatalogReportTargetType.LineUp => query.Where(x => x.LineUpId != null),
                CatalogReportTargetType.LineUpMember => query.Where(x => x.LineUpMemberId != null),
                CatalogReportTargetType.TitleCredit => query.Where(x => x.TitleCreditId != null),
                CatalogReportTargetType.SongCredit => query.Where(x => x.SongCreditId != null),
                CatalogReportTargetType.Release => query.Where(x => x.ReleaseId != null),
                CatalogReportTargetType.ReleaseMedium => query.Where(x => x.ReleaseMediumId != null),
                CatalogReportTargetType.Track => query.Where(x => x.TrackId != null),
                CatalogReportTargetType.Recording => query.Where(x => x.RecordingId != null),
                CatalogReportTargetType.RecordingVersion => query.Where(x => x.RecordingVersionId != null),
                _ => query.Where(_ => false),
            };
        if (cursorCreatedAt.HasValue && cursorId.HasValue)
            query = query.Where(x => x.CreatedAt > cursorCreatedAt.Value || (x.CreatedAt == cursorCreatedAt.Value && x.Id.CompareTo(cursorId.Value) > 0));
        var rows = await query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).Take(pageSize + 1).ToListAsync(cancellationToken);
        return new CommunityReportPageRows<CatalogInformationReport>(rows.Take(pageSize).ToArray(), rows.Count > pageSize);
    }

    public void AddModerationAction(CommentModerationAction action) =>
        dbContext.CommentModerationActions.Add(action);

    public void AddCommentReviewAction(CommentReportReviewAction action) =>
        dbContext.CommentReportReviewActions.Add(action);

    public void AddCatalogReviewAction(CatalogInformationReportReviewAction action) =>
        dbContext.CatalogInformationReportReviewActions.Add(action);

    public async Task<CommunityReportPageRows<CommentReportReviewAction>> ListCommentReviewHistoryPageAsync(
        Guid reportId, DateTimeOffset? cursorCreatedAt, Guid? cursorId, int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.CommentReportReviewActions.AsNoTracking()
            .Where(x => x.ReportId == reportId);
        if (cursorCreatedAt.HasValue && cursorId.HasValue)
        {
            var timestamp = cursorCreatedAt.Value;
            var id = cursorId.Value;
            query = query.Where(x => x.CreatedAt > timestamp ||
                (x.CreatedAt == timestamp && x.Id.CompareTo(id) > 0));
        }

        var rows = await query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Take(pageSize + 1).ToListAsync(cancellationToken);
        var hasMore = rows.Count > pageSize;
        if (hasMore) rows.RemoveAt(rows.Count - 1);
        return new CommunityReportPageRows<CommentReportReviewAction>(rows, hasMore);
    }

    public async Task<CommunityReportPageRows<CatalogInformationReportReviewAction>> ListCatalogReviewHistoryPageAsync(
        Guid reportId, DateTimeOffset? cursorCreatedAt, Guid? cursorId, int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.CatalogInformationReportReviewActions.AsNoTracking()
            .Where(x => x.ReportId == reportId);
        if (cursorCreatedAt.HasValue && cursorId.HasValue)
        {
            var timestamp = cursorCreatedAt.Value;
            var id = cursorId.Value;
            query = query.Where(x => x.CreatedAt > timestamp ||
                (x.CreatedAt == timestamp && x.Id.CompareTo(id) > 0));
        }

        var rows = await query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Take(pageSize + 1).ToListAsync(cancellationToken);
        var hasMore = rows.Count > pageSize;
        if (hasMore) rows.RemoveAt(rows.Count - 1);
        return new CommunityReportPageRows<CatalogInformationReportReviewAction>(rows, hasMore);
    }
}
