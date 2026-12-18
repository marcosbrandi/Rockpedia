using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Community;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Community;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

public sealed class CommunityStore(CatalogDbContext dbContext) : ICommunityStore
{
    public Task<LocalUser?> FindUserByIdAsync(
        Guid userId, CancellationToken cancellationToken) =>
        dbContext.Users.FirstOrDefaultAsync(
            user => user.Id == userId && !user.IsDeleted, cancellationToken);

    public Task<LocalUser?> FindUserByExternalIdentityAsync(
        string issuer, string subject, CancellationToken cancellationToken) =>
        dbContext.Users.FirstOrDefaultAsync(
            user => user.Issuer == issuer && user.Subject == subject && !user.IsDeleted,
            cancellationToken);

    public void AddUser(LocalUser user) => dbContext.Users.Add(user);

    public Task<TitleRating?> FindRatingAsync(
        Guid userId, Guid titleId, bool includeDeleted,
        CancellationToken cancellationToken) =>
        dbContext.TitleRatings.FirstOrDefaultAsync(
            rating => rating.UserId == userId && rating.TitleId == titleId &&
                      (includeDeleted || !rating.IsDeleted),
            cancellationToken);

    public void AddRating(TitleRating rating) => dbContext.TitleRatings.Add(rating);

    public Task<SongRating?> FindSongRatingAsync(
        Guid userId, Guid songId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.SongRatings.FirstOrDefaultAsync(
            rating => rating.UserId == userId && rating.SongId == songId &&
                      (includeDeleted || !rating.IsDeleted), cancellationToken);

    public void AddSongRating(SongRating rating) => dbContext.SongRatings.Add(rating);

    public async Task<IReadOnlyList<SongRating>> ListLiveRatingsForSongAsync(
        Guid songId, CancellationToken cancellationToken) =>
        await dbContext.SongRatings.AsNoTracking()
            .Where(rating => rating.SongId == songId && !rating.IsDeleted)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TitleRating>> ListLiveRatingsForTitleAsync(
        Guid titleId, CancellationToken cancellationToken) =>
        await dbContext.TitleRatings.AsNoTracking()
            .Where(rating => rating.TitleId == titleId && !rating.IsDeleted)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RankingEntryResult>> ListRankingAsync(
        int minVotes, int limit, CancellationToken cancellationToken)
    {
        var rows = await (
            from rating in dbContext.TitleRatings.AsNoTracking()
            join title in dbContext.Titles.AsNoTracking()
                on rating.TitleId equals title.Id
            join artist in dbContext.Artists.AsNoTracking()
                on title.ArtistId equals artist.Id
            join titleType in dbContext.TitleTypes.AsNoTracking()
                on title.TitleTypeId equals titleType.Id
            where !rating.IsDeleted && !title.IsDeleted && !artist.IsDeleted &&
                  title.Status == CatalogStatus.Published &&
                  artist.Status == CatalogStatus.Published &&
                  titleType.IsActive && titleType.IsRatingEligible
            select new
            {
                title.Id,
                TitleName = title.Name,
                ArtistId = artist.Id,
                ArtistName = artist.Name,
                rating.Score,
            }).ToListAsync(cancellationToken);

        return rows
            .GroupBy(row => new { row.Id, row.TitleName, row.ArtistId, row.ArtistName })
            .Select(group => new RankingEntryResult(
                group.Key.Id, group.Key.TitleName, group.Key.ArtistId,
                group.Key.ArtistName,
                Math.Round(group.Average(row => row.Score), 2), group.Count()))
            .Where(entry => entry.RatingCount >= minVotes)
            .OrderByDescending(entry => entry.AverageScore)
            .ThenByDescending(entry => entry.RatingCount)
            .ThenBy(entry => entry.TitleName)
            .Take(limit)
            .ToList();
    }

    public Task<CollectionItem?> FindCollectionItemAsync(
        Guid userId, Guid titleId, bool includeDeleted,
        CancellationToken cancellationToken) =>
        dbContext.CollectionItems.FirstOrDefaultAsync(
            item => item.UserId == userId && item.TitleId == titleId &&
                    (includeDeleted || !item.IsDeleted),
            cancellationToken);

    public void AddCollectionItem(CollectionItem item) =>
        dbContext.CollectionItems.Add(item);

    public async Task<IReadOnlyList<CollectionRow>> ListCollectionAsync(
        Guid userId, CancellationToken cancellationToken)
    {
        var rows = await (
            from item in dbContext.CollectionItems.AsNoTracking()
            join title in dbContext.Titles.AsNoTracking()
                on item.TitleId equals title.Id
            join artist in dbContext.Artists.AsNoTracking()
                on title.ArtistId equals artist.Id
            where item.UserId == userId && !item.IsDeleted
            orderby item.AddedAt, item.Id
            select new { Item = item, TitleName = title.Name, ArtistId = artist.Id, ArtistName = artist.Name })
            .ToListAsync(cancellationToken);
        return rows
            .Select(row => new CollectionRow(
                row.Item, row.TitleName, row.ArtistId, row.ArtistName))
            .ToList();
    }

    public Task<Comment?> FindCommentByIdAsync(
        Guid commentId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.Comments.FirstOrDefaultAsync(
            comment => comment.Id == commentId && (includeDeleted || !comment.IsDeleted),
            cancellationToken);

    public void AddComment(Comment comment) => dbContext.Comments.Add(comment);

    public async Task<CommentPageRows> ListCommentsPageAsync(
        CommentTargetType targetType, Guid targetId, Guid? callerUserId, bool includeHidden,
        DateTimeOffset? cursorCreatedAt, Guid? cursorId, bool oldestFirst, int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Comments.AsNoTracking()
            .Where(comment => !comment.IsDeleted);
        query = targetType switch
        {
            CommentTargetType.Title => query.Where(comment => comment.TitleId == targetId),
            CommentTargetType.Artist => query.Where(comment => comment.ArtistId == targetId),
            CommentTargetType.Song => query.Where(comment => comment.SongId == targetId),
            _ => query.Where(comment => false),
        };
        if (!includeHidden)
        {
            query = query.Where(comment =>
                comment.ModerationState == CommentModerationState.Visible ||
                (callerUserId.HasValue && comment.AuthorUserId == callerUserId.Value));
        }

        if (cursorCreatedAt.HasValue && cursorId.HasValue)
        {
            var timestamp = cursorCreatedAt.Value;
            var id = cursorId.Value;
            query = oldestFirst
                ? query.Where(comment => comment.CreatedAt > timestamp ||
                    (comment.CreatedAt == timestamp && comment.Id.CompareTo(id) > 0))
                : query.Where(comment => comment.CreatedAt < timestamp ||
                    (comment.CreatedAt == timestamp && comment.Id.CompareTo(id) < 0));
        }

        var ordered = from comment in query
                      join author in dbContext.Users.AsNoTracking()
                          on comment.AuthorUserId equals author.Id
                      select new { Comment = comment, AuthorDisplayName = author.DisplayName };
        var rows = oldestFirst
            ? await ordered.OrderBy(row => row.Comment.CreatedAt)
                .ThenBy(row => row.Comment.Id)
                .Take(pageSize + 1).ToListAsync(cancellationToken)
            : await ordered.OrderByDescending(row => row.Comment.CreatedAt)
                .ThenByDescending(row => row.Comment.Id)
                .Take(pageSize + 1).ToListAsync(cancellationToken);

        var hasMore = rows.Count > pageSize;
        if (hasMore)
            rows.RemoveAt(rows.Count - 1);
        return new CommentPageRows(
            rows.Select(row => new CommentRow(row.Comment, row.AuthorDisplayName)).ToList(),
            hasMore);
    }
}
