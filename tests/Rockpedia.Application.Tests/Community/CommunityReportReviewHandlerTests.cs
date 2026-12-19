using Rockpedia.Application.Common;
using Rockpedia.Application.Community;
using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Community;

namespace Rockpedia.Application.Tests.Community;

public sealed class CommunityReportReviewHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 17, 16, 0, 0, TimeSpan.Zero);

    private readonly ReviewStore _store = new();
    private readonly ReviewUnitOfWork _unitOfWork = new();
    private readonly CommunityReportReviewHandlers _handlers =
        null!;

    private readonly ActorContext _admin =
        ActorContext.Admin("admin:42", Guid.CreateVersion7());

    public CommunityReportReviewHandlerTests()
    {
        _handlers = new CommunityReportReviewHandlers(
            _store, _unitOfWork, new FixedTimeProvider(Now), new TestCursorProtector());
    }

    [Fact]
    public async Task ReviewHistory_IsAdminOnlyAndIncludesPrivateNotes()
    {
        var report = CommentReport.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(),
            CommentReportReason.Other, null, Now);
        _store.CommentReports.Add(report);
        _store.CommentHistory.Add(CommentReportReviewAction.Create(
            report.Id, CommentReportStatus.Submitted, CommentReportStatus.UnderReview,
            _admin.ActorId, null, "Only administrators may read this.", Now));

        var denied = await _handlers.HandleAsync(
            new GetCommentReportReviewHistoryQuery(
                ActorContext.Visitor(Guid.CreateVersion7()), report.Id),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Forbidden, denied.Status);

        var result = await _handlers.HandleAsync(
            new GetCommentReportReviewHistoryQuery(_admin, report.Id),
            CancellationToken.None);
        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!.Items);
        Assert.Equal("Only administrators may read this.", result.Value.Items[0].InternalNote);
    }

    [Fact]
    public async Task CommentReviewHistory_UsesBoundedPagesAndRejectsCrossContextCursor()
    {
        var report = CommentReport.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(),
            CommentReportReason.Other, null, Now);
        _store.CommentReports.Add(report);
        for (var i = 0; i < 5; i++)
        {
            var from = i == 0 ? CommentReportStatus.Submitted : CommentReportStatus.UnderReview;
            var to = i == 0 ? CommentReportStatus.UnderReview : CommentReportStatus.Closed;
            _store.CommentHistory.Add(CommentReportReviewAction.Create(
                report.Id, from, to, _admin.ActorId, $"Resolution {i}", $"Private {i}",
                Now.AddMinutes(i)));
        }

        var first = await _handlers.HandleAsync(
            new GetCommentReportReviewHistoryQuery(_admin, report.Id, Limit: 2),
            CancellationToken.None);
        Assert.True(first.IsSuccess);
        Assert.Equal(2, first.Value!.Items.Count);
        Assert.True(first.Value.HasMore);
        Assert.NotNull(first.Value.NextCursor);

        var second = await _handlers.HandleAsync(
            new GetCommentReportReviewHistoryQuery(
                _admin, report.Id, first.Value.NextCursor, 2),
            CancellationToken.None);
        Assert.True(second.IsSuccess);
        Assert.Equal(2, second.Value!.Items.Count);
        Assert.True(second.Value.HasMore);
        Assert.NotEqual(first.Value.Items[1].Id, second.Value.Items[0].Id);

        var last = await _handlers.HandleAsync(
            new GetCommentReportReviewHistoryQuery(
                _admin, report.Id, second.Value.NextCursor, 2),
            CancellationToken.None);
        Assert.True(last.IsSuccess);
        Assert.Single(last.Value!.Items);
        Assert.False(last.Value.HasMore);
        Assert.Null(last.Value.NextCursor);

        var otherAdmin = ActorContext.Admin("admin:other", Guid.CreateVersion7());
        var wrongActor = await _handlers.HandleAsync(
            new GetCommentReportReviewHistoryQuery(
                otherAdmin, report.Id, first.Value.NextCursor, 2),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, wrongActor.Status);

        var otherReport = Guid.CreateVersion7();
        var wrongReport = await _handlers.HandleAsync(
            new GetCommentReportReviewHistoryQuery(
                _admin, otherReport, first.Value.NextCursor, 2),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, wrongReport.Status);

        var wrongKind = await _handlers.HandleAsync(
            new GetCatalogReportReviewHistoryQuery(
                _admin, report.Id, first.Value.NextCursor, 2),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, wrongKind.Status);
    }

    [Fact]
    public async Task CatalogReviewHistory_UsesIndependentCursorContextAndBoundedPages()
    {
        var report = CatalogInformationReport.Create(
            Guid.CreateVersion7(), CatalogReportTargetType.Title, Guid.CreateVersion7(),
            CatalogInformationReportReason.Other, null, "Report", null, null, Now);
        _store.CatalogReports.Add(report);
        var transitions = new[]
        {
            (From: CatalogInformationReportStatus.Submitted,
                To: CatalogInformationReportStatus.UnderReview),
            (From: CatalogInformationReportStatus.UnderReview,
                To: CatalogInformationReportStatus.AcceptedForCorrection),
            (From: CatalogInformationReportStatus.AcceptedForCorrection,
                To: CatalogInformationReportStatus.Corrected),
        };
        for (var i = 0; i < transitions.Length; i++)
        {
            var transition = transitions[i];
            _store.CatalogHistory.Add(CatalogInformationReportReviewAction.Create(
                report.Id, transition.From, transition.To, _admin.ActorId,
                $"Resolution {i}", $"Private {i}", Now.AddMinutes(i)));
        }

        var first = await _handlers.HandleAsync(
            new GetCatalogReportReviewHistoryQuery(_admin, report.Id, Limit: 2),
            CancellationToken.None);
        Assert.True(first.IsSuccess);
        Assert.Equal(2, first.Value!.Items.Count);
        Assert.True(first.Value.HasMore);
        Assert.NotNull(first.Value.NextCursor);

        var second = await _handlers.HandleAsync(
            new GetCatalogReportReviewHistoryQuery(_admin, report.Id, first.Value.NextCursor, 2),
            CancellationToken.None);
        Assert.True(second.IsSuccess);
        Assert.Single(second.Value!.Items);
        Assert.False(second.Value.HasMore);

        var commentKind = await _handlers.HandleAsync(
            new GetCommentReportReviewHistoryQuery(_admin, report.Id, first.Value.NextCursor, 2),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, commentKind.Status);

        var invalidLimit = await _handlers.HandleAsync(
            new GetCatalogReportReviewHistoryQuery(_admin, report.Id, Limit: 101),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, invalidLimit.Status);
    }

    [Fact]
    public async Task Queue_RequiresAdminAndReturnsOldestFirstBoundedReports()
    {
        var userId = Guid.CreateVersion7();
        var newer = CommentReport.Create(userId, Guid.CreateVersion7(),
            CommentReportReason.Other, null, Now);
        var older = CommentReport.Create(userId, Guid.CreateVersion7(),
            CommentReportReason.Other, null, Now.AddMinutes(-1));
        var resolved = CommentReport.Create(userId, Guid.CreateVersion7(),
            CommentReportReason.Other, null, Now.AddMinutes(-2));
        resolved.ResolveNoAction("No violation found.", Now.AddMinutes(-1));
        _store.CommentReports.AddRange([newer, older, resolved]);

        var pendingCatalog = CatalogInformationReport.Create(
            userId, CatalogReportTargetType.Title, Guid.CreateVersion7(),
            CatalogInformationReportReason.Other, null, "Pending issue", null, null, Now);
        var resolvedCatalog = CatalogInformationReport.Create(
            userId, CatalogReportTargetType.Song, Guid.CreateVersion7(),
            CatalogInformationReportReason.Other, null, "Resolved issue", null, null, Now.AddMinutes(-2));
        resolvedCatalog.Resolve(
            CatalogInformationReportStatus.NotSubstantiated, "No correction needed.", Now.AddMinutes(-1));
        _store.CatalogReports.AddRange([pendingCatalog, resolvedCatalog]);

        var denied = await _handlers.HandleAsync(
            new ListAdminCommunityReportsQuery(
                ActorContext.User(userId, "user", Guid.CreateVersion7()),
                null, null, null, false),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Forbidden, denied.Status);

        var result = await _handlers.HandleAsync(
            new ListAdminCommunityReportsQuery(_admin, null, null, null, false, 1),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!.CommentReports);
        Assert.Equal(older.Id, result.Value.CommentReports[0].Id);
        Assert.Single(result.Value.CatalogReports);
        Assert.Equal(pendingCatalog.Id, result.Value.CatalogReports[0].Id);
    }

    [Fact]
    public async Task AdminQueues_UseIndependentBoundedCursorsAndRejectFilterOrActorReuse()
    {
        var userId = Guid.CreateVersion7();
        var comments = Enumerable.Range(0, 3).Select(i => CommentReport.Create(
            userId, Guid.CreateVersion7(), CommentReportReason.Other, null, Now.AddMinutes(i))).ToArray();
        var catalog = Enumerable.Range(0, 3).Select(i => CatalogInformationReport.Create(
            userId, CatalogReportTargetType.Title, Guid.CreateVersion7(), CatalogInformationReportReason.Other,
            null, $"Catalog {i}", null, null, Now.AddMinutes(i))).ToArray();
        _store.CommentReports.AddRange(comments);
        _store.CatalogReports.AddRange(catalog);

        var first = await _handlers.HandleAsync(new ListAdminCommunityReportsQuery(
            _admin, null, null, null, false, 1), CancellationToken.None);
        Assert.True(first.IsSuccess);
        Assert.Single(first.Value!.CommentReports);
        Assert.Single(first.Value.CatalogReports);
        Assert.True(first.Value.HasMoreCommentReports);
        Assert.True(first.Value.HasMoreCatalogReports);
        Assert.NotNull(first.Value.NextCommentCursor);
        Assert.NotNull(first.Value.NextCatalogCursor);

        var second = await _handlers.HandleAsync(new ListAdminCommunityReportsQuery(
            _admin, null, null, null, false, 1, first.Value.NextCommentCursor, first.Value.NextCatalogCursor), CancellationToken.None);
        Assert.True(second.IsSuccess);
        Assert.NotEqual(first.Value.CommentReports[0].Id, second.Value!.CommentReports[0].Id);
        Assert.NotEqual(first.Value.CatalogReports[0].Id, second.Value.CatalogReports[0].Id);

        var wrongFilter = await _handlers.HandleAsync(new ListAdminCommunityReportsQuery(
            _admin, CommentReportStatus.Closed, null, null, false, 1, first.Value.NextCommentCursor), CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, wrongFilter.Status);
        var wrongActor = await _handlers.HandleAsync(new ListAdminCommunityReportsQuery(
            ActorContext.Admin("admin:other", Guid.CreateVersion7()), null, null, null, false, 1,
            first.Value.NextCommentCursor), CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, wrongActor.Status);
        var wrongQueue = await _handlers.HandleAsync(new ListAdminCommunityReportsQuery(
            _admin, null, null, null, false, 1, null, first.Value.NextCommentCursor), CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, wrongQueue.Status);
    }

    [Fact]
    public async Task ActionTaken_CreatesModerationAndReviewHistoryAndRedactsAuditText()
    {
        var reporterId = Guid.CreateVersion7();
        var comment = Comment.Create(reporterId, CommentTargetType.Title,
            Guid.CreateVersion7(), "private comment body", Now);
        var report = CommentReport.Create(reporterId, comment.Id,
            CommentReportReason.HarassmentOrAbuse, "private report explanation", Now);
        _store.Comments.Add(comment);
        _store.CommentReports.Add(report);

        var result = await _handlers.HandleAsync(
            new ReviewCommentReportCommand(
                _admin, report.Id, CommentReportStatus.ActionTaken, null,
                CommentModerationActionType.Hide,
                CommentModerationReason.HarassmentOrAbuse,
                "targeted abuse", "Comment hidden after review.", "private admin note"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("action_taken", result.Value!.Status);
        Assert.Equal(CommentModerationState.Hidden, comment.ModerationState);
        Assert.Single(_store.ModerationActions);
        Assert.Single(_store.CommentHistory);
        Assert.Equal(_store.ModerationActions[0].Id, report.ModerationActionId);
        Assert.Equal("private admin note", _store.CommentHistory[0].InternalNote);
        Assert.Equal("Comment hidden after review.", _store.CommentHistory[0].ResolutionSummary);
        Assert.Single(_unitOfWork.Committed);
        Assert.DoesNotContain("private comment body", _unitOfWork.Committed[0].BeforeJson);
        Assert.DoesNotContain("private report explanation", _unitOfWork.Committed[0].AfterJson);
        Assert.DoesNotContain("private admin note", _unitOfWork.Committed[0].AfterJson);
    }

    [Fact]
    public async Task ActionTaken_RequiresActionAndReason()
    {
        var reporterId = Guid.CreateVersion7();
        var comment = Comment.Create(reporterId, CommentTargetType.Title,
            Guid.CreateVersion7(), "body", Now);
        var report = CommentReport.Create(reporterId, comment.Id,
            CommentReportReason.Other, null, Now);
        _store.Comments.Add(comment);
        _store.CommentReports.Add(report);

        var result = await _handlers.HandleAsync(
            new ReviewCommentReportCommand(
                _admin, report.Id, CommentReportStatus.ActionTaken, null,
                null, null, null, "Resolved.", null),
            CancellationToken.None);

        Assert.Equal(UseCaseStatus.ValidationFailed, result.Status);
        Assert.Empty(_store.ModerationActions);
        Assert.Empty(_store.CommentHistory);
        Assert.Equal(CommentReportStatus.Submitted, report.Status);
    }

    [Fact]
    public async Task DuplicateCommentReport_MustReferenceSameComment()
    {
        var reporterId = Guid.CreateVersion7();
        var commentId = Guid.CreateVersion7();
        var report = CommentReport.Create(reporterId, commentId,
            CommentReportReason.Other, null, Now);
        var unrelated = CommentReport.Create(reporterId, Guid.CreateVersion7(),
            CommentReportReason.Other, null, Now);
        _store.CommentReports.AddRange([report, unrelated]);

        var result = await _handlers.HandleAsync(
            new ReviewCommentReportCommand(
                _admin, report.Id, CommentReportStatus.Duplicate, unrelated.Id,
                null, null, null, null, null),
            CancellationToken.None);

        Assert.Equal(UseCaseStatus.ValidationFailed, result.Status);
        Assert.Equal(CommentReportStatus.Submitted, report.Status);
        Assert.Empty(_store.CommentHistory);
    }

    [Fact]
    public async Task DirectModeration_RecordsImmutableActionWithoutNeedingAReport()
    {
        var authorId = Guid.CreateVersion7();
        var comment = Comment.Create(authorId, CommentTargetType.Song,
            Guid.CreateVersion7(), "comment body", Now);
        _store.Comments.Add(comment);

        var result = await _handlers.HandleAsync(
            new ModerateCommentCommand(
                _admin, comment.Id, CommentModerationActionType.Remove,
                CommentModerationReason.SpamOrAdvertising, "Repeated advertising."),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Removed", result.Value!.ModerationState);
        Assert.Equal(CommentModerationState.Removed, comment.ModerationState);
        Assert.Single(_store.ModerationActions);
        Assert.Empty(_store.CommentHistory);
        Assert.DoesNotContain("comment body", _unitOfWork.Committed[0].BeforeJson);
        Assert.DoesNotContain("Repeated advertising.", _unitOfWork.Committed[0].AfterJson);
    }

    [Fact]
    public async Task DirectModeration_RejectsNonAdmin()
    {
        var authorId = Guid.CreateVersion7();
        var comment = Comment.Create(authorId, CommentTargetType.Song,
            Guid.CreateVersion7(), "comment body", Now);
        _store.Comments.Add(comment);

        var result = await _handlers.HandleAsync(
            new ModerateCommentCommand(
                ActorContext.User(authorId, "user", Guid.CreateVersion7()),
                comment.Id, CommentModerationActionType.Remove,
                CommentModerationReason.Other, null),
            CancellationToken.None);

        Assert.Equal(UseCaseStatus.Forbidden, result.Status);
        Assert.Empty(_store.ModerationActions);
        Assert.Equal(CommentModerationState.Visible, comment.ModerationState);
    }

    [Fact]
    public async Task CatalogReview_AcceptsForCorrectionButDoesNotPretendCatalogWasEdited()
    {
        var reporterId = Guid.CreateVersion7();
        var report = CatalogInformationReport.Create(
            reporterId, CatalogReportTargetType.Title, Guid.CreateVersion7(),
            CatalogInformationReportReason.IncorrectInformation, "releaseDate",
            "Release date is wrong.", "1984-01-01", null, Now);
        _store.CatalogReports.Add(report);

        var result = await _handlers.HandleAsync(
            new ReviewCatalogInformationReportCommand(
                _admin, report.Id, CatalogInformationReportStatus.AcceptedForCorrection,
                null, "Evidence confirms a correction is needed.", "Internal verification."),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("accepted_for_correction", result.Value!.Status);
        Assert.Null(report.CatalogEditAuditEventId);
        Assert.Single(_store.CatalogHistory);
        Assert.Equal("Internal verification.", _store.CatalogHistory[0].InternalNote);
        Assert.Single(_unitOfWork.Committed);

        var corrected = await _handlers.HandleAsync(
            new ReviewCatalogInformationReportCommand(
                _admin, report.Id, CatalogInformationReportStatus.Corrected,
                null, "Corrected.", null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, corrected.Status);
    }

    [Fact]
    public async Task CatalogDuplicate_MustReferenceSameTypedTarget()
    {
        var reporterId = Guid.CreateVersion7();
        var targetId = Guid.CreateVersion7();
        var report = CatalogInformationReport.Create(
            reporterId, CatalogReportTargetType.Title, targetId,
            CatalogInformationReportReason.Other, null, "Issue A", null, null, Now);
        var unrelated = CatalogInformationReport.Create(
            reporterId, CatalogReportTargetType.Song, targetId,
            CatalogInformationReportReason.Other, null, "Issue B", null, null, Now);
        _store.CatalogReports.AddRange([report, unrelated]);

        var result = await _handlers.HandleAsync(
            new ReviewCatalogInformationReportCommand(
                _admin, report.Id, CatalogInformationReportStatus.Duplicate,
                unrelated.Id, null, null),
            CancellationToken.None);

        Assert.Equal(UseCaseStatus.ValidationFailed, result.Status);
        Assert.Equal(CatalogInformationReportStatus.Submitted, report.Status);
        Assert.Empty(_store.CatalogHistory);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class ReviewStore : ICommunityReportReviewStore
    {
        public List<CommentReport> CommentReports { get; } = [];
        public List<CatalogInformationReport> CatalogReports { get; } = [];
        public List<Comment> Comments { get; } = [];
        public List<CommentModerationAction> ModerationActions { get; } = [];
        public List<CommentReportReviewAction> CommentHistory { get; } = [];
        public List<CatalogInformationReportReviewAction> CatalogHistory { get; } = [];

        public Task<CommentReport?> FindCommentReportForReviewAsync(
            Guid reportId, CancellationToken cancellationToken) =>
            Task.FromResult(CommentReports.FirstOrDefault(x => x.Id == reportId));

        public Task<CatalogInformationReport?> FindCatalogReportForReviewAsync(
            Guid reportId, CancellationToken cancellationToken) =>
            Task.FromResult(CatalogReports.FirstOrDefault(x => x.Id == reportId));

        public Task<Comment?> FindCommentForModerationAsync(
            Guid commentId, CancellationToken cancellationToken) =>
            Task.FromResult(Comments.FirstOrDefault(x => x.Id == commentId));

        public Task<CommunityReportPageRows<CommentReport>> ListCommentReportsForReviewPageAsync(
            CommentReportStatus? status, bool reconsiderationOnly, DateTimeOffset? cursorCreatedAt,
            Guid? cursorId, int pageSize, CancellationToken cancellationToken)
        {
            var query = CommentReports.AsEnumerable().Where(x => status is null
                ? x.Status is CommentReportStatus.Submitted or CommentReportStatus.UnderReview
                : x.Status == status).Where(x => !reconsiderationOnly || x.ReconsiderationRequestedAt is not null);
            if (cursorCreatedAt.HasValue && cursorId.HasValue)
                query = query.Where(x => x.CreatedAt > cursorCreatedAt.Value || (x.CreatedAt == cursorCreatedAt.Value && x.Id.CompareTo(cursorId.Value) > 0));
            var rows = query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).Take(pageSize + 1).ToArray();
            return Task.FromResult(new CommunityReportPageRows<CommentReport>(rows.Take(pageSize).ToArray(), rows.Length > pageSize));
        }

        public Task<CommunityReportPageRows<CatalogInformationReport>> ListCatalogReportsForReviewPageAsync(
            CatalogInformationReportStatus? status, CatalogReportTargetType? targetType,
            bool reconsiderationOnly, DateTimeOffset? cursorCreatedAt, Guid? cursorId,
            int pageSize, CancellationToken cancellationToken)
        {
            var query = CatalogReports.AsEnumerable().Where(x => status is null
                ? x.Status is CatalogInformationReportStatus.Submitted or CatalogInformationReportStatus.UnderReview or CatalogInformationReportStatus.AcceptedForCorrection
                : x.Status == status).Where(x => targetType is null || x.TargetType == targetType)
                .Where(x => !reconsiderationOnly || x.ReconsiderationRequestedAt is not null);
            if (cursorCreatedAt.HasValue && cursorId.HasValue)
                query = query.Where(x => x.CreatedAt > cursorCreatedAt.Value || (x.CreatedAt == cursorCreatedAt.Value && x.Id.CompareTo(cursorId.Value) > 0));
            var rows = query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).Take(pageSize + 1).ToArray();
            return Task.FromResult(new CommunityReportPageRows<CatalogInformationReport>(rows.Take(pageSize).ToArray(), rows.Length > pageSize));
        }

        public void AddModerationAction(CommentModerationAction action) => ModerationActions.Add(action);
        public void AddCommentReviewAction(CommentReportReviewAction action) => CommentHistory.Add(action);
        public void AddCatalogReviewAction(CatalogInformationReportReviewAction action) => CatalogHistory.Add(action);
        public Task<CommunityReportPageRows<CommentReportReviewAction>> ListCommentReviewHistoryPageAsync(
            Guid reportId, DateTimeOffset? cursorCreatedAt, Guid? cursorId, int pageSize,
            CancellationToken cancellationToken)
        {
            var query = CommentHistory.Where(x => x.ReportId == reportId);
            if (cursorCreatedAt.HasValue && cursorId.HasValue)
                query = query.Where(x => x.CreatedAt > cursorCreatedAt.Value ||
                    (x.CreatedAt == cursorCreatedAt.Value && x.Id.CompareTo(cursorId.Value) > 0));
            var rows = query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
                .Take(pageSize + 1).ToArray();
            var hasMore = rows.Length > pageSize;
            return Task.FromResult(new CommunityReportPageRows<CommentReportReviewAction>(
                rows.Take(pageSize).ToArray(), hasMore));
        }

        public Task<CommunityReportPageRows<CatalogInformationReportReviewAction>> ListCatalogReviewHistoryPageAsync(
            Guid reportId, DateTimeOffset? cursorCreatedAt, Guid? cursorId, int pageSize,
            CancellationToken cancellationToken)
        {
            var query = CatalogHistory.Where(x => x.ReportId == reportId);
            if (cursorCreatedAt.HasValue && cursorId.HasValue)
                query = query.Where(x => x.CreatedAt > cursorCreatedAt.Value ||
                    (x.CreatedAt == cursorCreatedAt.Value && x.Id.CompareTo(cursorId.Value) > 0));
            var rows = query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
                .Take(pageSize + 1).ToArray();
            var hasMore = rows.Length > pageSize;
            return Task.FromResult(new CommunityReportPageRows<CatalogInformationReportReviewAction>(
                rows.Take(pageSize).ToArray(), hasMore));
        }
    }

    private sealed class ReviewUnitOfWork : ICatalogUnitOfWork
    {
        public List<AuditEntry> Committed { get; } = [];

        public Task CommitAsync(AuditEntry auditEntry, CancellationToken cancellationToken)
        {
            Committed.Add(auditEntry);
            return Task.CompletedTask;
        }

        public Task RecordFailedAttemptAsync(AuditEntry auditEntry, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}
