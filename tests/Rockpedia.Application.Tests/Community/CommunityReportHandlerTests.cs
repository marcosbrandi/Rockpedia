using Rockpedia.Application.Common;
using Rockpedia.Application.Community;
using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Community;

namespace Rockpedia.Application.Tests.Community;

public sealed class CommunityReportHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 17, 15, 0, 0, TimeSpan.Zero);

    private readonly FakeReportStore _store = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly CommunityReportCommandHandlers _commands;
    private readonly CommunityReportQueryHandlers _queries;
    private readonly Guid _userId = Guid.CreateVersion7();
    private readonly ActorContext _actor;

    public CommunityReportHandlerTests()
    {
        _actor = ActorContext.User(_userId, "user-1", Guid.CreateVersion7());
        _store.ReporterIds.Add(_userId);
        _commands = new CommunityReportCommandHandlers(
            _store, _unitOfWork, new FixedTimeProvider(Now));
        _queries = new CommunityReportQueryHandlers(_store);
    }

    [Fact]
    public async Task SubmitCommentReport_StoresPrivateReportAndRedactsTextFromAudit()
    {
        var comment = Comment.Create(
            Guid.CreateVersion7(), CommentTargetType.Title, Guid.CreateVersion7(),
            "A comment that should not be copied into audit history.", Now);
        _store.Comments.Add(comment);

        var result = await _commands.HandleAsync(
            new SubmitCommentReportCommand(
                _actor, comment.Id, CommentReportReason.SpamOrAdvertising,
                "  private explanation  "),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("submitted", result.Value!.Status);
        Assert.Equal("private explanation", result.Value.Explanation);
        Assert.Single(_store.CommentReports);
        Assert.Single(_unitOfWork.Committed);
        Assert.DoesNotContain("private explanation", _unitOfWork.Committed[0].AfterJson);
        Assert.Contains("\"explanationLength\":19", _unitOfWork.Committed[0].AfterJson);
    }

    [Fact]
    public async Task SubmitCommentReport_AsVisitor_IsForbidden()
    {
        var result = await _commands.HandleAsync(
            new SubmitCommentReportCommand(
                ActorContext.Visitor(Guid.CreateVersion7()), Guid.CreateVersion7(),
                CommentReportReason.Other, null),
            CancellationToken.None);

        Assert.Equal(UseCaseStatus.Forbidden, result.Status);
        Assert.Empty(_store.CommentReports);
    }

    [Fact]
    public async Task SubmitCommentReport_RejectsUnknownReason()
    {
        var comment = Comment.Create(
            _userId, CommentTargetType.Title, Guid.CreateVersion7(), "A comment.", Now);
        _store.Comments.Add(comment);

        var result = await _commands.HandleAsync(
            new SubmitCommentReportCommand(
                _actor, comment.Id, (CommentReportReason)999, null),
            CancellationToken.None);

        Assert.Equal(UseCaseStatus.ValidationFailed, result.Status);
        Assert.Empty(_store.CommentReports);
    }

    [Fact]
    public async Task SubmitCatalogReport_UnpublishedTarget_IsNotFound()
    {
        _store.CatalogTargetExists = false;
        var result = await _commands.HandleAsync(
            new SubmitCatalogInformationReportCommand(
                _actor, CatalogReportTargetType.Artist, Guid.CreateVersion7(),
                CatalogInformationReportReason.Other, null, "Incorrect.", null, null),
            CancellationToken.None);

        Assert.Equal(UseCaseStatus.NotFound, result.Status);
        Assert.Empty(_store.CatalogReports);
    }

    [Fact]
    public async Task SubmitCommentReport_HiddenOrRemovedComment_IsNotFound()
    {
        var comment = Comment.Create(
            _userId, CommentTargetType.Title, Guid.CreateVersion7(), "Unsafe", Now);
        comment.Hide(Now);
        _store.Comments.Add(comment);

        var result = await _commands.HandleAsync(
            new SubmitCommentReportCommand(
                _actor, comment.Id, CommentReportReason.Other, null),
            CancellationToken.None);

        Assert.Equal(UseCaseStatus.NotFound, result.Status);
        Assert.Empty(_store.CommentReports);
    }

    [Fact]
    public async Task SubmitCatalogReport_ValidatesTargetAndKeepsReporterScope()
    {
        var result = await _commands.HandleAsync(
            new SubmitCatalogInformationReportCommand(
                _actor, CatalogReportTargetType.Artist, Guid.CreateVersion7(),
                CatalogInformationReportReason.IncorrectInformation, "OriginCountryCode",
                "The origin is incorrect.", "Corrected value", "Additional context"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Artist", result.Value!.TargetType);
        Assert.Equal("submitted", result.Value.Status);
        Assert.Single(_store.CatalogReports);

        var mine = await _queries.HandleAsync(
            new ListMyCommunityReportsQuery(_actor), CancellationToken.None);
        Assert.True(mine.IsSuccess);
        Assert.Single(mine.Value!.CatalogReports);
        Assert.Empty(mine.Value.CommentReports);

        var otherActor = ActorContext.User(Guid.CreateVersion7(), "user-2", Guid.CreateVersion7());
        var other = await _queries.HandleAsync(
            new ListMyCommunityReportsQuery(otherActor), CancellationToken.None);
        Assert.Empty(other.Value!.CatalogReports);
    }

    [Fact]
    public async Task CatalogReport_FieldKeyMustBelongToTheSelectedTargetType()
    {
        var invalid = await _commands.HandleAsync(
            new SubmitCatalogInformationReportCommand(
                _actor, CatalogReportTargetType.Artist, Guid.CreateVersion7(),
                CatalogInformationReportReason.IncorrectInformation, "RecordingDate",
                "Invalid field for an artist.", null, null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, invalid.Status);
        Assert.Empty(_store.CatalogReports);

        var valid = await _commands.HandleAsync(
            new SubmitCatalogInformationReportCommand(
                _actor, CatalogReportTargetType.Artist, Guid.CreateVersion7(),
                CatalogInformationReportReason.IncorrectInformation, "originCountryCode",
                "The origin country is incorrect.", null, null),
            CancellationToken.None);
        Assert.True(valid.IsSuccess);
        Assert.Equal("originCountryCode", valid.Value!.FieldKey);
    }

    [Fact]
    public void CatalogReportFieldAllowlist_ReferencesRealEditablePropertiesOnly()
    {
        var targetTypes = new Dictionary<CatalogReportTargetType, Type>
        {
            [CatalogReportTargetType.Artist] = typeof(Artist),
            [CatalogReportTargetType.Person] = typeof(Person),
            [CatalogReportTargetType.Title] = typeof(Title),
            [CatalogReportTargetType.Song] = typeof(Song),
            [CatalogReportTargetType.LineUp] = typeof(LineUp),
            [CatalogReportTargetType.LineUpMember] = typeof(LineUpMember),
            [CatalogReportTargetType.TitleCredit] = typeof(TitleCredit),
            [CatalogReportTargetType.SongCredit] = typeof(SongCredit),
            [CatalogReportTargetType.Release] = typeof(Release),
            [CatalogReportTargetType.ReleaseMedium] = typeof(ReleaseMedium),
            [CatalogReportTargetType.Track] = typeof(Track),
            [CatalogReportTargetType.Recording] = typeof(Recording),
            [CatalogReportTargetType.RecordingVersion] = typeof(RecordingVersion),
        };

        var allowed = CatalogReportFieldKeys.EnumerateAllowed().ToArray();
        Assert.Equal(13, targetTypes.Count);
        Assert.NotEmpty(allowed);
        foreach (var (targetType, fieldKey) in allowed)
        {
            Assert.True(targetTypes.TryGetValue(targetType, out var entityType));
            Assert.NotNull(entityType!.GetProperty(fieldKey));
            Assert.DoesNotContain(fieldKey, new[]
            {
                "Id", "CreatedAt", "UpdatedAt", "IsDeleted", "Status", "MergedIntoId",
            });
        }
    }

    [Fact]
    public async Task MyReports_UsesIndependentTwentyItemPagesAndRejectsCrossUserOrTypeCursors()
    {
        for (var index = 0; index < 25; index++)
        {
            _store.CommentReports.Add(CommentReport.Create(
                _userId, Guid.CreateVersion7(), CommentReportReason.Other,
                $"Report {index}", Now.AddSeconds(index)));
            _store.CatalogReports.Add(CatalogInformationReport.Create(
                _userId, CatalogReportTargetType.Artist, Guid.CreateVersion7(),
                CatalogInformationReportReason.Other, null, $"Catalog {index}",
                null, null, Now.AddSeconds(index)));
        }

        var first = await _queries.HandleAsync(
            new ListMyCommunityReportsQuery(_actor), CancellationToken.None);
        Assert.True(first.IsSuccess);
        Assert.Equal(20, first.Value!.CommentReports.Count);
        Assert.Equal(20, first.Value.CatalogReports.Count);
        Assert.True(first.Value.HasMoreCommentReports);
        Assert.True(first.Value.HasMoreCatalogReports);
        Assert.NotNull(first.Value.NextCommentCursor);
        Assert.NotNull(first.Value.NextCatalogCursor);

        var second = await _queries.HandleAsync(
            new ListMyCommunityReportsQuery(
                _actor, first.Value.NextCommentCursor, first.Value.NextCatalogCursor),
            CancellationToken.None);
        Assert.Equal(5, second.Value!.CommentReports.Count);
        Assert.Equal(5, second.Value.CatalogReports.Count);
        Assert.False(second.Value.HasMoreCommentReports);
        Assert.False(second.Value.HasMoreCatalogReports);

        var wrongKind = await _queries.HandleAsync(
            new ListMyCommunityReportsQuery(
                _actor, CatalogCursor: first.Value.NextCommentCursor),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, wrongKind.Status);

        var otherActor = ActorContext.User(
            Guid.CreateVersion7(), "other", Guid.CreateVersion7());
        var wrongUser = await _queries.HandleAsync(
            new ListMyCommunityReportsQuery(
                otherActor, CommentCursor: first.Value.NextCommentCursor),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, wrongUser.Status);
    }

    [Fact]
    public async Task Reconsideration_IsReporterScopedAndCanOnlyBeRequestedOnce()
    {
        var report = CommentReport.Create(
            _userId, Guid.CreateVersion7(), CommentReportReason.Other, null, Now);
        report.ResolveNoAction("No policy breach found.", Now);
        _store.CommentReports.Add(report);

        var result = await _commands.HandleAsync(
            new RequestCommentReportReconsiderationCommand(
                _actor, report.Id, "New evidence is available."),
            CancellationToken.None);
        Assert.True(result.IsSuccess);
        Assert.Equal("New evidence is available.", result.Value!.ReconsiderationEvidence);

        var second = await _commands.HandleAsync(
            new RequestCommentReportReconsiderationCommand(
                _actor, report.Id, "Another request."),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, second.Status);

        var notOwner = ActorContext.User(Guid.CreateVersion7(), "user-2", Guid.CreateVersion7());
        var privateResult = await _commands.HandleAsync(
            new RequestCommentReportReconsiderationCommand(
                notOwner, report.Id, "Try to see someone else's report."),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.NotFound, privateResult.Status);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeReportStore : ICommunityReportStore
    {
        public List<Guid> ReporterIds { get; } = [];
        public List<Comment> Comments { get; } = [];
        public List<CommentReport> CommentReports { get; } = [];
        public List<CatalogInformationReport> CatalogReports { get; } = [];
        public bool CatalogTargetExists { get; set; } = true;

        public Task<bool> ReporterExistsAsync(Guid reporterUserId, CancellationToken cancellationToken) =>
            Task.FromResult(ReporterIds.Contains(reporterUserId));

        public Task<Comment?> FindReportableCommentAsync(Guid commentId, CancellationToken cancellationToken) =>
            Task.FromResult(Comments.FirstOrDefault(x =>
                x.Id == commentId && !x.IsDeleted && x.ModerationState == CommentModerationState.Visible));

        public Task<bool> IsReportableCatalogTargetAsync(
            CatalogReportTargetType targetType, Guid targetId, CancellationToken cancellationToken) =>
            Task.FromResult(CatalogTargetExists);

        public void AddCommentReport(CommentReport report) => CommentReports.Add(report);
        public void AddCatalogInformationReport(CatalogInformationReport report) => CatalogReports.Add(report);

        public Task<CommentReport?> FindCommentReportForReporterAsync(
            Guid reportId, Guid reporterUserId, CancellationToken cancellationToken) =>
            Task.FromResult(CommentReports.FirstOrDefault(x =>
                x.Id == reportId && x.ReporterUserId == reporterUserId));

        public Task<CatalogInformationReport?> FindCatalogReportForReporterAsync(
            Guid reportId, Guid reporterUserId, CancellationToken cancellationToken) =>
            Task.FromResult(CatalogReports.FirstOrDefault(x =>
                x.Id == reportId && x.ReporterUserId == reporterUserId));

        public Task<CommunityReportPageRows<CommentReport>> ListCommentReportsForReporterPageAsync(
            Guid reporterUserId, DateTimeOffset? cursorCreatedAt, Guid? cursorId,
            int pageSize, CancellationToken cancellationToken)
        {
            var query = CommentReports.Where(x => x.ReporterUserId == reporterUserId);
            if (cursorCreatedAt.HasValue && cursorId.HasValue)
                query = query.Where(x => x.CreatedAt < cursorCreatedAt.Value ||
                    (x.CreatedAt == cursorCreatedAt.Value && x.Id.CompareTo(cursorId.Value) < 0));
            var rows = query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
                .Take(pageSize + 1).ToList();
            var hasMore = rows.Count > pageSize;
            if (hasMore) rows.RemoveAt(rows.Count - 1);
            return Task.FromResult(new CommunityReportPageRows<CommentReport>(rows, hasMore));
        }

        public Task<CommunityReportPageRows<CatalogInformationReport>> ListCatalogReportsForReporterPageAsync(
            Guid reporterUserId, DateTimeOffset? cursorCreatedAt, Guid? cursorId,
            int pageSize, CancellationToken cancellationToken)
        {
            var query = CatalogReports.Where(x => x.ReporterUserId == reporterUserId);
            if (cursorCreatedAt.HasValue && cursorId.HasValue)
                query = query.Where(x => x.CreatedAt < cursorCreatedAt.Value ||
                    (x.CreatedAt == cursorCreatedAt.Value && x.Id.CompareTo(cursorId.Value) < 0));
            var rows = query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
                .Take(pageSize + 1).ToList();
            var hasMore = rows.Count > pageSize;
            if (hasMore) rows.RemoveAt(rows.Count - 1);
            return Task.FromResult(new CommunityReportPageRows<CatalogInformationReport>(rows, hasMore));
        }
    }

    private sealed class FakeUnitOfWork : ICatalogUnitOfWork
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
