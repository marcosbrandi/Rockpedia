using System.Text.Json;
using System.Globalization;
using System.Text;
using Rockpedia.Application.Artists;
using Rockpedia.Application.Common;
using Rockpedia.Application.Songs;
using Rockpedia.Application.Titles;
using Rockpedia.Application.TitleTypes;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Community;

namespace Rockpedia.Application.Community;

public sealed record LocalUserResult(
    Guid Id, string? Issuer, string? Subject, string DisplayName,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static LocalUserResult From(LocalUser user) => new(
        user.Id, user.Issuer, user.Subject, user.DisplayName,
        user.CreatedAt, user.UpdatedAt);
}

public sealed record TitleRatingResult(
    Guid Id, Guid UserId, Guid TitleId, decimal Score, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static TitleRatingResult From(TitleRating rating) => new(
        rating.Id, rating.UserId, rating.TitleId, rating.Score, rating.IsDeleted,
        rating.CreatedAt, rating.UpdatedAt);
}

public sealed record SongRatingResult(
    Guid Id, Guid UserId, Guid SongId, decimal Score, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static SongRatingResult From(SongRating rating) => new(
        rating.Id, rating.UserId, rating.SongId, rating.Score, rating.IsDeleted,
        rating.CreatedAt, rating.UpdatedAt);
}

public sealed record SongRatingSummaryResult(
    Guid SongId, decimal? AverageScore, int RatingCount, decimal? MyScore);

/// <summary>Public rating aggregate for one Title, plus the caller's own
/// score when a local user is known and the TitleType eligibility flags
/// the UI needs to show or hide the actions.</summary>
public sealed record TitleRatingSummaryResult(
    Guid TitleId,
    decimal? AverageScore,
    int RatingCount,
    decimal? MyScore,
    bool IsRatingEligible,
    bool IsCollectionEligible);

public sealed record RankingEntryResult(
    Guid TitleId, string TitleName, Guid ArtistId, string ArtistName,
    decimal AverageScore, int RatingCount);

public sealed record CollectionItemResult(
    Guid Id, Guid UserId, Guid TitleId, string? TitleName, Guid? ArtistId,
    string? ArtistName, string Status, string? PersonalNote,
    DateTimeOffset AddedAt, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record CommentResult(
    Guid Id, string TargetType, Guid TargetId, Guid AuthorUserId,
    string AuthorDisplayName, string Body, string ModerationState,
    bool IsMine, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, DateTimeOffset? EditedAt);

/// <summary>Comment plus its author's display name, as read by the store.</summary>
public sealed record CommentRow(Comment Comment, string AuthorDisplayName);

public sealed record CommentPageRows(IReadOnlyList<CommentRow> Items, bool HasMore);
public sealed record CommentPageResult(
    IReadOnlyList<CommentResult> Items, string? NextCursor, bool HasMore);

/// <summary>Collection item plus Title/Artist display data.</summary>
public sealed record CollectionRow(
    CollectionItem Item, string TitleName, Guid ArtistId, string ArtistName);

public sealed record GetOrCreateLocalUserCommand(
    ActorContext Actor, string? Issuer, string? Subject, string DisplayName);
public sealed record RateTitleCommand(ActorContext Actor, Guid TitleId, decimal Score);
public sealed record RateSongCommand(ActorContext Actor, Guid SongId, decimal Score);
public sealed record RemoveSongRatingCommand(ActorContext Actor, Guid SongId);
public sealed record RemoveTitleRatingCommand(ActorContext Actor, Guid TitleId);
public sealed record SetCollectionItemCommand(
    ActorContext Actor, Guid TitleId, string Status, string? PersonalNote);
public sealed record RemoveCollectionItemCommand(ActorContext Actor, Guid TitleId);
public sealed record AddCommentCommand(
    ActorContext Actor, string TargetType, Guid TargetId, string Body);
public sealed record EditCommentCommand(ActorContext Actor, Guid CommentId, string Body);
public sealed record DeleteCommentCommand(ActorContext Actor, Guid CommentId);

public sealed record GetTitleRatingSummaryQuery(ActorContext? Actor, Guid TitleId);
public sealed record GetSongRatingSummaryQuery(ActorContext? Actor, Guid SongId);
public sealed record GetRankingQuery(int MinVotes = 1, int Limit = 50);
public sealed record ListCommentsQuery(
    ActorContext? Actor, string TargetType, Guid TargetId, bool IncludeHidden = false,
    string? Cursor = null, bool OldestFirst = false);
public sealed record GetMyCollectionQuery(ActorContext Actor);
public sealed record GetMyCollectionItemQuery(ActorContext Actor, Guid TitleId);

public interface ICommunityStore
{
    Task<LocalUser?> FindUserByIdAsync(Guid userId, CancellationToken cancellationToken);
    Task<LocalUser?> FindUserByExternalIdentityAsync(
        string issuer, string subject, CancellationToken cancellationToken);
    void AddUser(LocalUser user);

    Task<TitleRating?> FindRatingAsync(
        Guid userId, Guid titleId, bool includeDeleted,
        CancellationToken cancellationToken);
    void AddRating(TitleRating rating);
    Task<IReadOnlyList<TitleRating>> ListLiveRatingsForTitleAsync(
        Guid titleId, CancellationToken cancellationToken);
    Task<SongRating?> FindSongRatingAsync(
        Guid userId, Guid songId, bool includeDeleted, CancellationToken cancellationToken);
    void AddSongRating(SongRating rating);
    Task<IReadOnlyList<SongRating>> ListLiveRatingsForSongAsync(
        Guid songId, CancellationToken cancellationToken);

    /// <summary>Ranking over Published, rating-eligible Titles only.</summary>
    Task<IReadOnlyList<RankingEntryResult>> ListRankingAsync(
        int minVotes, int limit, CancellationToken cancellationToken);

    Task<CollectionItem?> FindCollectionItemAsync(
        Guid userId, Guid titleId, bool includeDeleted,
        CancellationToken cancellationToken);
    void AddCollectionItem(CollectionItem item);
    Task<IReadOnlyList<CollectionRow>> ListCollectionAsync(
        Guid userId, CancellationToken cancellationToken);

    Task<Comment?> FindCommentByIdAsync(
        Guid commentId, bool includeDeleted, CancellationToken cancellationToken);
    void AddComment(Comment comment);
    Task<CommentPageRows> ListCommentsPageAsync(
        CommentTargetType targetType, Guid targetId, Guid? callerUserId, bool includeHidden,
        DateTimeOffset? cursorCreatedAt, Guid? cursorId, bool oldestFirst, int pageSize,
        CancellationToken cancellationToken);
}

/// <summary>
/// Audit snapshots for community writes. Comment bodies and personal
/// notes are user content and stay out of the audit payload (Q9
/// redaction); only their presence/length is recorded.
/// </summary>
internal static class CommunitySnapshot
{
    public static string Serialize(LocalUser user) => JsonSerializer.Serialize(new
    {
        id = user.Id, issuer = user.Issuer, subject = user.Subject,
        displayName = user.DisplayName, isDeleted = user.IsDeleted,
        createdAt = user.CreatedAt, updatedAt = user.UpdatedAt,
    });

    public static string Serialize(TitleRating rating) => JsonSerializer.Serialize(new
    {
        id = rating.Id, userId = rating.UserId, titleId = rating.TitleId,
        score = rating.Score, isDeleted = rating.IsDeleted,
        createdAt = rating.CreatedAt, updatedAt = rating.UpdatedAt,
    });

    public static string Serialize(SongRating rating) => JsonSerializer.Serialize(new
    {
        id = rating.Id, userId = rating.UserId, songId = rating.SongId,
        score = rating.Score, isDeleted = rating.IsDeleted,
        createdAt = rating.CreatedAt, updatedAt = rating.UpdatedAt,
    });

    public static string Serialize(CollectionItem item) => JsonSerializer.Serialize(new
    {
        id = item.Id, userId = item.UserId, titleId = item.TitleId,
        status = item.Status.ToStorageValue(),
        hasPersonalNote = item.PersonalNote is not null,
        addedAt = item.AddedAt, isDeleted = item.IsDeleted,
        createdAt = item.CreatedAt, updatedAt = item.UpdatedAt,
    });

    public static string Serialize(Comment comment) => JsonSerializer.Serialize(new
    {
        id = comment.Id, authorUserId = comment.AuthorUserId,
        targetType = comment.TargetType.ToStorageValue(),
        targetId = comment.TargetId,
        bodyLength = comment.Body.Length,
        moderationState = comment.ModerationState.ToStorageValue(),
        isDeleted = comment.IsDeleted,
        createdAt = comment.CreatedAt, updatedAt = comment.UpdatedAt,
        editedAt = comment.EditedAt,
    });
}

/// <summary>
/// Community writes: ratings, private collection and comments. These are
/// separate resources from the shared catalog and never enter the
/// editorial workflow; comment moderation is its own process and never
/// mutates catalog records. Every write is audited (Q9), moderation
/// included. Identity is server-derived through
/// <see cref="ActorContext.LocalUserId"/>; a Visitor cannot write.
/// </summary>
public sealed class CommunityCommandHandlers(
    ICommunityStore communityStore,
    ITitleStore titleStore,
    IArtistStore artistStore,
    ISongStore songStore,
    ITitleTypeStore titleTypeStore,
    ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    /// <summary>
    /// Provisions the local user for a validated external identity
    /// (iss + sub), or returns the existing one. Until Auth-Gateway
    /// login lands this is only exercised by the Development user.
    /// </summary>
    public async Task<UseCaseResult<LocalUserResult>> HandleAsync(
        GetOrCreateLocalUserCommand command, CancellationToken cancellationToken)
    {
        if (command.Issuer is not null && command.Subject is not null)
        {
            var existing = await communityStore.FindUserByExternalIdentityAsync(
                command.Issuer.Trim(), command.Subject.Trim(), cancellationToken);
            if (existing is not null)
            {
                return UseCaseResult<LocalUserResult>.Success(
                    LocalUserResult.From(existing));
            }
        }

        LocalUser user;
        try
        {
            user = LocalUser.Create(
                command.Issuer, command.Subject, command.DisplayName,
                timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<LocalUserResult>.ValidationFailed(exception.Message);
        }

        communityStore.AddUser(user);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(LocalUser),
            user.Id, "create", beforeJson: null, CommunitySnapshot.Serialize(user),
            () => LocalUserResult.From(user), cancellationToken);
    }

    public async Task<UseCaseResult<TitleRatingResult>> HandleAsync(
        RateTitleCommand command, CancellationToken cancellationToken)
    {
        if (command.Actor.LocalUserId is not { } userId)
        {
            return UseCaseResult<TitleRatingResult>.Forbidden(
                "Only a logged-in user can rate a title.");
        }

        var titleCheck = await CheckTitleEligibilityAsync(
            command.TitleId, rating: true, cancellationToken);
        if (titleCheck is not null)
        {
            return UseCaseResult<TitleRatingResult>.ValidationFailed(titleCheck);
        }

        var now = timeProvider.GetUtcNow();
        var existing = await communityStore.FindRatingAsync(
            userId, command.TitleId, includeDeleted: true, cancellationToken);
        if (existing is null)
        {
            TitleRating rating;
            try
            {
                rating = TitleRating.Create(userId, command.TitleId, command.Score, now);
            }
            catch (DomainException exception)
            {
                return UseCaseResult<TitleRatingResult>.ValidationFailed(exception.Message);
            }

            communityStore.AddRating(rating);
            return await CatalogUseCaseSupport.CommitAsync(
                unitOfWork, command.Actor, now, nameof(TitleRating), rating.Id,
                "create", beforeJson: null, CommunitySnapshot.Serialize(rating),
                () => TitleRatingResult.From(rating), cancellationToken);
        }

        var beforeJson = CommunitySnapshot.Serialize(existing);
        try
        {
            existing.ChangeScore(command.Score, now);
        }
        catch (DomainException exception)
        {
            await RecordFailureAsync(
                command.Actor, nameof(TitleRating), existing.Id, "update",
                exception.Message, cancellationToken);
            return UseCaseResult<TitleRatingResult>.ValidationFailed(exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(TitleRating), existing.Id,
            "update", beforeJson, CommunitySnapshot.Serialize(existing),
            () => TitleRatingResult.From(existing), cancellationToken);
    }

    public async Task<UseCaseResult<SongRatingResult>> HandleAsync(
        RateSongCommand command, CancellationToken cancellationToken)
    {
        if (command.Actor.LocalUserId is not { } userId)
            return UseCaseResult<SongRatingResult>.Forbidden("Only a logged-in user can rate a song.");

        var song = await songStore.FindByIdAsync(command.SongId, includeDeleted: false, cancellationToken);
        if (song is null || song.Status != CatalogStatus.Published)
            return UseCaseResult<SongRatingResult>.NotFound("Song not found or not published.");

        var now = timeProvider.GetUtcNow();
        var existing = await communityStore.FindSongRatingAsync(userId, command.SongId, true, cancellationToken);
        if (existing is null)
        {
            SongRating rating;
            try { rating = SongRating.Create(userId, command.SongId, command.Score, now); }
            catch (DomainException exception) { return UseCaseResult<SongRatingResult>.ValidationFailed(exception.Message); }
            communityStore.AddSongRating(rating);
            return await CatalogUseCaseSupport.CommitAsync(
                unitOfWork, command.Actor, now, nameof(SongRating), rating.Id,
                "create", null, CommunitySnapshot.Serialize(rating),
                () => SongRatingResult.From(rating), cancellationToken);
        }

        var beforeJson = CommunitySnapshot.Serialize(existing);
        try { existing.ChangeScore(command.Score, now); }
        catch (DomainException exception)
        {
            await RecordFailureAsync(command.Actor, nameof(SongRating), existing.Id, "update",
                exception.Message, cancellationToken);
            return UseCaseResult<SongRatingResult>.ValidationFailed(exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(SongRating), existing.Id,
            "update", beforeJson, CommunitySnapshot.Serialize(existing),
            () => SongRatingResult.From(existing), cancellationToken);
    }

    public async Task<UseCaseResult<SongRatingResult>> HandleAsync(
        RemoveSongRatingCommand command, CancellationToken cancellationToken)
    {
        if (command.Actor.LocalUserId is not { } userId)
            return UseCaseResult<SongRatingResult>.Forbidden("Only a logged-in user can remove a rating.");

        var existing = await communityStore.FindSongRatingAsync(userId, command.SongId, false, cancellationToken);
        if (existing is null) return UseCaseResult<SongRatingResult>.NotFound("Rating not found.");

        var beforeJson = CommunitySnapshot.Serialize(existing);
        existing.SoftDelete(timeProvider.GetUtcNow());
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(SongRating),
            existing.Id, "soft_delete", beforeJson, CommunitySnapshot.Serialize(existing),
            () => SongRatingResult.From(existing), cancellationToken);
    }

    public async Task<UseCaseResult<TitleRatingResult>> HandleAsync(
        RemoveTitleRatingCommand command, CancellationToken cancellationToken)
    {
        if (command.Actor.LocalUserId is not { } userId)
        {
            return UseCaseResult<TitleRatingResult>.Forbidden(
                "Only a logged-in user can remove a rating.");
        }

        var existing = await communityStore.FindRatingAsync(
            userId, command.TitleId, includeDeleted: false, cancellationToken);
        if (existing is null)
        {
            return UseCaseResult<TitleRatingResult>.NotFound("Rating not found.");
        }

        var beforeJson = CommunitySnapshot.Serialize(existing);
        existing.SoftDelete(timeProvider.GetUtcNow());
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(TitleRating),
            existing.Id, "soft_delete", beforeJson,
            CommunitySnapshot.Serialize(existing),
            () => TitleRatingResult.From(existing), cancellationToken);
    }

    public async Task<UseCaseResult<CollectionItemResult>> HandleAsync(
        SetCollectionItemCommand command, CancellationToken cancellationToken)
    {
        if (command.Actor.LocalUserId is not { } userId)
        {
            return UseCaseResult<CollectionItemResult>.Forbidden(
                "Only a logged-in user can manage a collection.");
        }

        CollectionItemStatus status;
        try
        {
            status = CollectionItemStatusExtensions.ParseCollectionItemStatus(command.Status);
        }
        catch (DomainException exception)
        {
            return UseCaseResult<CollectionItemResult>.ValidationFailed(exception.Message);
        }

        var titleCheck = await CheckTitleEligibilityAsync(
            command.TitleId, rating: false, cancellationToken);
        if (titleCheck is not null)
        {
            return UseCaseResult<CollectionItemResult>.ValidationFailed(titleCheck);
        }

        var now = timeProvider.GetUtcNow();
        var existing = await communityStore.FindCollectionItemAsync(
            userId, command.TitleId, includeDeleted: true, cancellationToken);
        if (existing is null)
        {
            CollectionItem item;
            try
            {
                item = CollectionItem.Create(
                    userId, command.TitleId, status, command.PersonalNote, now);
            }
            catch (DomainException exception)
            {
                return UseCaseResult<CollectionItemResult>.ValidationFailed(
                    exception.Message);
            }

            communityStore.AddCollectionItem(item);
            return await CatalogUseCaseSupport.CommitAsync(
                unitOfWork, command.Actor, now, nameof(CollectionItem), item.Id,
                "create", beforeJson: null, CommunitySnapshot.Serialize(item),
                () => ToResult(item), cancellationToken);
        }

        var beforeJson = CommunitySnapshot.Serialize(existing);
        try
        {
            existing.Update(status, command.PersonalNote, now);
        }
        catch (DomainException exception)
        {
            await RecordFailureAsync(
                command.Actor, nameof(CollectionItem), existing.Id, "update",
                exception.Message, cancellationToken);
            return UseCaseResult<CollectionItemResult>.ValidationFailed(exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(CollectionItem), existing.Id,
            "update", beforeJson, CommunitySnapshot.Serialize(existing),
            () => ToResult(existing), cancellationToken);
    }

    public async Task<UseCaseResult<CollectionItemResult>> HandleAsync(
        RemoveCollectionItemCommand command, CancellationToken cancellationToken)
    {
        if (command.Actor.LocalUserId is not { } userId)
        {
            return UseCaseResult<CollectionItemResult>.Forbidden(
                "Only a logged-in user can manage a collection.");
        }

        var existing = await communityStore.FindCollectionItemAsync(
            userId, command.TitleId, includeDeleted: false, cancellationToken);
        if (existing is null)
        {
            return UseCaseResult<CollectionItemResult>.NotFound(
                "Collection item not found.");
        }

        var beforeJson = CommunitySnapshot.Serialize(existing);
        existing.SoftDelete(timeProvider.GetUtcNow());
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(),
            nameof(CollectionItem), existing.Id, "soft_delete", beforeJson,
            CommunitySnapshot.Serialize(existing),
            () => ToResult(existing), cancellationToken);
    }

    public async Task<UseCaseResult<CommentResult>> HandleAsync(
        AddCommentCommand command, CancellationToken cancellationToken)
    {
        if (command.Actor.LocalUserId is not { } userId)
        {
            return UseCaseResult<CommentResult>.Forbidden(
                "Only a logged-in user can comment.");
        }

        CommentTargetType targetType;
        try
        {
            targetType = CommentTargetTypeExtensions.ParseCommentTargetType(
                command.TargetType);
        }
        catch (DomainException exception)
        {
            return UseCaseResult<CommentResult>.ValidationFailed(exception.Message);
        }

        if (!await IsTargetPublishedAsync(targetType, command.TargetId, cancellationToken))
        {
            return UseCaseResult<CommentResult>.NotFound("Comment target not found.");
        }

        var author = await communityStore.FindUserByIdAsync(userId, cancellationToken);
        if (author is null)
        {
            return UseCaseResult<CommentResult>.Forbidden("Local user not found.");
        }

        Comment comment;
        try
        {
            comment = Comment.Create(
                userId, targetType, command.TargetId, command.Body,
                timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<CommentResult>.ValidationFailed(exception.Message);
        }

        communityStore.AddComment(comment);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(Comment),
            comment.Id, "create", beforeJson: null,
            CommunitySnapshot.Serialize(comment),
            () => ToResult(comment, author.DisplayName, userId), cancellationToken);
    }

    public async Task<UseCaseResult<CommentResult>> HandleAsync(
        EditCommentCommand command, CancellationToken cancellationToken)
    {
        var comment = await communityStore.FindCommentByIdAsync(
            command.CommentId, includeDeleted: false, cancellationToken);
        if (comment is null)
        {
            return UseCaseResult<CommentResult>.NotFound("Comment not found.");
        }

        if (command.Actor.LocalUserId != comment.AuthorUserId)
        {
            await RecordFailureAsync(
                command.Actor, nameof(Comment), comment.Id, "edit",
                "Forbidden: only the author can edit a comment.", cancellationToken);
            return UseCaseResult<CommentResult>.Forbidden(
                "Only the author can edit a comment.");
        }

        var beforeJson = CommunitySnapshot.Serialize(comment);
        try
        {
            comment.Edit(command.Body, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await RecordFailureAsync(
                command.Actor, nameof(Comment), comment.Id, "edit",
                exception.Message, cancellationToken);
            return UseCaseResult<CommentResult>.ValidationFailed(exception.Message);
        }

        var author = await communityStore.FindUserByIdAsync(
            comment.AuthorUserId, cancellationToken);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(Comment),
            comment.Id, "edit", beforeJson, CommunitySnapshot.Serialize(comment),
            () => ToResult(comment, author?.DisplayName ?? string.Empty,
                command.Actor.LocalUserId),
            cancellationToken);
    }

    /// <summary>Only the author may delete their own comment. Administrator
    /// moderation is a separate reasoned action with immutable history.</summary>
    public async Task<UseCaseResult<CommentResult>> HandleAsync(
        DeleteCommentCommand command, CancellationToken cancellationToken)
    {
        var comment = await communityStore.FindCommentByIdAsync(
            command.CommentId, includeDeleted: false, cancellationToken);
        if (comment is null)
            return UseCaseResult<CommentResult>.NotFound("Comment not found.");

        if (command.Actor.LocalUserId != comment.AuthorUserId)
        {
            await RecordFailureAsync(
                command.Actor, nameof(Comment), comment.Id, "author_delete",
                "Forbidden: only the author can delete a comment.", cancellationToken);
            return UseCaseResult<CommentResult>.Forbidden(
                "Only the author can delete a comment.");
        }

        var beforeJson = CommunitySnapshot.Serialize(comment);
        var now = timeProvider.GetUtcNow();
        comment.SoftDelete(now);
        var author = await communityStore.FindUserByIdAsync(
            comment.AuthorUserId, cancellationToken);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(Comment), comment.Id,
            "author_delete", beforeJson, CommunitySnapshot.Serialize(comment),
            () => ToResult(comment, author?.DisplayName ?? string.Empty,
                command.Actor.LocalUserId),
            cancellationToken);
    }

    /// <summary>Returns a validation message, or null when the Title is
    /// Published and its type is eligible for the requested action.</summary>
    private async Task<string?> CheckTitleEligibilityAsync(
        Guid titleId, bool rating, CancellationToken cancellationToken)
    {
        var title = await titleStore.FindByIdAsync(
            titleId, includeDeleted: false, cancellationToken);
        if (title is null || title.Status != CatalogStatus.Published)
        {
            return "Title not found or not published.";
        }

        var titleType = await titleTypeStore.FindByIdAsync(
            title.TitleTypeId, includeDeleted: false, cancellationToken);
        if (titleType is null || !titleType.IsActive)
        {
            return "Title type is not active.";
        }

        if (rating && !titleType.IsRatingEligible)
        {
            return "This title type is not eligible for rating.";
        }

        if (!rating && !titleType.IsCollectionEligible)
        {
            return "This title type is not eligible for collection.";
        }

        return null;
    }

    private async Task<bool> IsTargetPublishedAsync(
        CommentTargetType targetType, Guid targetId, CancellationToken cancellationToken)
    {
        switch (targetType)
        {
            case CommentTargetType.Title:
                var title = await titleStore.FindByIdAsync(
                    targetId, includeDeleted: false, cancellationToken);
                return title is { Status: CatalogStatus.Published };
            case CommentTargetType.Artist:
                var artist = await artistStore.FindByIdAsync(
                    targetId, includeDeleted: false, cancellationToken);
                return artist is { Status: CatalogStatus.Published };
            case CommentTargetType.Song:
                var song = await songStore.FindByIdAsync(
                    targetId, includeDeleted: false, cancellationToken);
                return song is { Status: CatalogStatus.Published };
            default:
                return false;
        }
    }

    private Task RecordFailureAsync(
        ActorContext actor, string entityType, Guid entityId, string operation,
        string failureReason, CancellationToken cancellationToken) =>
        CatalogUseCaseSupport.RecordFailureAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), entityType, entityId,
            operation, failureReason, cancellationToken);

    internal static CollectionItemResult ToResult(CollectionItem item) => new(
        item.Id, item.UserId, item.TitleId, null, null, null,
        item.Status.ToStorageValue(), item.PersonalNote, item.AddedAt,
        item.IsDeleted, item.CreatedAt, item.UpdatedAt);

    internal static CommentResult ToResult(
        Comment comment, string authorDisplayName, Guid? callerUserId) => new(
        comment.Id, comment.TargetType.ToStorageValue(), comment.TargetId,
        comment.AuthorUserId, authorDisplayName, comment.Body,
        comment.ModerationState.ToStorageValue(),
        callerUserId == comment.AuthorUserId, comment.IsDeleted,
        comment.CreatedAt, comment.UpdatedAt, comment.EditedAt);
}

public sealed class CommunityQueryHandlers(
    ICommunityStore communityStore,
    ITitleStore titleStore,
    ITitleTypeStore titleTypeStore,
    ISongStore songStore)
{
    public async Task<UseCaseResult<TitleRatingSummaryResult>> HandleAsync(
        GetTitleRatingSummaryQuery query, CancellationToken cancellationToken)
    {
        var title = await titleStore.FindByIdAsync(
            query.TitleId, includeDeleted: false, cancellationToken);
        if (title is null ||
            (title.Status != CatalogStatus.Published && query.Actor?.IsAdmin != true))
        {
            return UseCaseResult<TitleRatingSummaryResult>.NotFound("Title not found.");
        }

        var titleType = await titleTypeStore.FindByIdAsync(
            title.TitleTypeId, includeDeleted: true, cancellationToken);
        var ratings = await communityStore.ListLiveRatingsForTitleAsync(
            query.TitleId, cancellationToken);
        decimal? myScore = null;
        if (query.Actor?.LocalUserId is { } userId)
        {
            myScore = ratings.FirstOrDefault(rating => rating.UserId == userId)?.Score;
        }

        return UseCaseResult<TitleRatingSummaryResult>.Success(
            new TitleRatingSummaryResult(
                query.TitleId,
                ratings.Count == 0
                    ? null
                    : Math.Round(ratings.Average(rating => rating.Score), 2),
                ratings.Count,
                myScore,
                titleType?.IsRatingEligible ?? false,
                titleType?.IsCollectionEligible ?? false));
    }

    public async Task<UseCaseResult<SongRatingSummaryResult>> HandleAsync(
        GetSongRatingSummaryQuery query, CancellationToken cancellationToken)
    {
        var song = await songStore.FindByIdAsync(query.SongId, includeDeleted: false, cancellationToken);
        if (song is null || (song.Status != CatalogStatus.Published && query.Actor?.IsAdmin != true))
            return UseCaseResult<SongRatingSummaryResult>.NotFound("Song not found.");

        var ratings = await communityStore.ListLiveRatingsForSongAsync(query.SongId, cancellationToken);
        var myScore = query.Actor?.LocalUserId is { } userId
            ? ratings.FirstOrDefault(r => r.UserId == userId)?.Score : null;
        return UseCaseResult<SongRatingSummaryResult>.Success(new SongRatingSummaryResult(
            query.SongId, ratings.Count == 0 ? null : Math.Round(ratings.Average(r => r.Score), 2),
            ratings.Count, myScore));
    }

    public async Task<UseCaseResult<IReadOnlyList<RankingEntryResult>>> HandleAsync(
        GetRankingQuery query, CancellationToken cancellationToken)
    {
        if (query.MinVotes < 1 || query.Limit is < 1 or > 200)
        {
            return UseCaseResult<IReadOnlyList<RankingEntryResult>>.ValidationFailed(
                "minVotes must be at least 1 and limit between 1 and 200.");
        }

        var ranking = await communityStore.ListRankingAsync(
            query.MinVotes, query.Limit, cancellationToken);
        return UseCaseResult<IReadOnlyList<RankingEntryResult>>.Success(ranking);
    }

    /// <summary>Returns a keyset-paginated comment page. Public callers see
    /// visible comments; authors also see their own moderated comments; Admins
    /// may explicitly request the full moderation view. Newest-first is the
    /// default and oldest-first is optional.</summary>
    public async Task<UseCaseResult<CommentPageResult>> HandleAsync(
        ListCommentsQuery query, CancellationToken cancellationToken)
    {
        CommentTargetType targetType;
        try
        {
            targetType = CommentTargetTypeExtensions.ParseCommentTargetType(
                query.TargetType);
        }
        catch (DomainException exception)
        {
            return UseCaseResult<CommentPageResult>.ValidationFailed(exception.Message);
        }

        const int pageSize = 20;
        var includeHidden = query.IncludeHidden && query.Actor?.IsAdmin == true;
        var callerUserId = query.Actor?.LocalUserId;
        DateTimeOffset? cursorCreatedAt = null;
        Guid? cursorId = null;
        if (!string.IsNullOrWhiteSpace(query.Cursor))
        {
            if (!TryDecodeCommentCursor(
                    query.Cursor, out var decodedCreatedAt, out var decodedId,
                    out var cursorTargetType, out var cursorTargetId,
                    out var cursorCallerUserId, out var cursorIncludesHidden,
                    out var cursorOldestFirst) ||
                cursorTargetType != targetType ||
                cursorTargetId != query.TargetId ||
                cursorCallerUserId != callerUserId ||
                cursorIncludesHidden != includeHidden ||
                cursorOldestFirst != query.OldestFirst)
                return UseCaseResult<CommentPageResult>.ValidationFailed(
                    "The comment cursor is invalid for this target, visibility, user or ordering.");
            cursorCreatedAt = decodedCreatedAt;
            cursorId = decodedId;
        }
        var page = await communityStore.ListCommentsPageAsync(
            targetType, query.TargetId, callerUserId, includeHidden,
            cursorCreatedAt, cursorId, query.OldestFirst, pageSize, cancellationToken);
        var items = page.Items
            .Select(row => CommunityCommandHandlers.ToResult(
                row.Comment, row.AuthorDisplayName, callerUserId))
            .ToList();
        var nextCursor = page.HasMore && page.Items.Count > 0
            ? EncodeCommentCursor(
                page.Items[^1].Comment.CreatedAt, page.Items[^1].Comment.Id,
                targetType, query.TargetId, callerUserId, includeHidden, query.OldestFirst)
            : null;
        return UseCaseResult<CommentPageResult>.Success(
            new CommentPageResult(items, nextCursor, page.HasMore));
    }

    private static string EncodeCommentCursor(
        DateTimeOffset createdAt, Guid id, CommentTargetType targetType,
        Guid targetId, Guid? callerUserId, bool includeHidden, bool oldestFirst)
    {
        var payload = string.Join('|',
            "v2", targetType.ToString(), targetId.ToString("D"),
            callerUserId?.ToString("D") ?? "-",
            includeHidden ? "h" : "p", oldestFirst ? "o" : "n",
            createdAt.UtcTicks.ToString(CultureInfo.InvariantCulture), id.ToString("D"));
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(payload))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static bool TryDecodeCommentCursor(
        string cursor, out DateTimeOffset createdAt, out Guid id,
        out CommentTargetType targetType, out Guid targetId,
        out Guid? callerUserId, out bool includeHidden, out bool oldestFirst)
    {
        createdAt = default;
        id = default;
        targetType = default;
        targetId = default;
        callerUserId = null;
        includeHidden = false;
        oldestFirst = false;
        try
        {
            var normalized = cursor.Replace('-', '+').Replace('_', '/');
            normalized = normalized.PadRight(
                normalized.Length + (4 - normalized.Length % 4) % 4, '=');
            var payload = Encoding.UTF8.GetString(Convert.FromBase64String(normalized));
            var parts = payload.Split('|');
            if (parts.Length != 8 || parts[0] != "v2" ||
                !Enum.TryParse(parts[1], ignoreCase: false, out targetType) ||
                !Enum.IsDefined(targetType) ||
                !Guid.TryParse(parts[2], out targetId) ||
                (parts[3] != "-" && !Guid.TryParse(parts[3], out _)) ||
                parts[4] is not ("h" or "p") ||
                parts[5] is not ("o" or "n") ||
                !long.TryParse(parts[6], NumberStyles.None,
                    CultureInfo.InvariantCulture, out var ticks) ||
                !Guid.TryParse(parts[7], out id) ||
                ticks < DateTimeOffset.MinValue.UtcTicks ||
                ticks > DateTimeOffset.MaxValue.UtcTicks)
                return false;

            if (parts[3] != "-")
                callerUserId = Guid.Parse(parts[3]);
            includeHidden = parts[4] == "h";
            oldestFirst = parts[5] == "o";
            createdAt = new DateTimeOffset(ticks, TimeSpan.Zero);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    public async Task<UseCaseResult<IReadOnlyList<CollectionItemResult>>> HandleAsync(
        GetMyCollectionQuery query, CancellationToken cancellationToken)
    {
        if (query.Actor.LocalUserId is not { } userId)
        {
            return UseCaseResult<IReadOnlyList<CollectionItemResult>>.Forbidden(
                "Only a logged-in user has a collection.");
        }

        var rows = await communityStore.ListCollectionAsync(userId, cancellationToken);
        return UseCaseResult<IReadOnlyList<CollectionItemResult>>.Success(
            rows.Select(row => new CollectionItemResult(
                row.Item.Id, row.Item.UserId, row.Item.TitleId, row.TitleName,
                row.ArtistId, row.ArtistName, row.Item.Status.ToStorageValue(),
                row.Item.PersonalNote, row.Item.AddedAt, row.Item.IsDeleted,
                row.Item.CreatedAt, row.Item.UpdatedAt)).ToList());
    }

    public async Task<UseCaseResult<CollectionItemResult?>> HandleAsync(
        GetMyCollectionItemQuery query, CancellationToken cancellationToken)
    {
        if (query.Actor.LocalUserId is not { } userId)
        {
            return UseCaseResult<CollectionItemResult?>.Forbidden(
                "Only a logged-in user has a collection.");
        }

        var item = await communityStore.FindCollectionItemAsync(
            userId, query.TitleId, includeDeleted: false, cancellationToken);
        return UseCaseResult<CollectionItemResult?>.Success(
            item is null ? null : CommunityCommandHandlers.ToResult(item));
    }
}
