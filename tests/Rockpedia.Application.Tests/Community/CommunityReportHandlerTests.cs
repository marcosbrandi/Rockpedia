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
                CatalogInformationReportReason.IncorrectInformation, "origin",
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

        public Task<IReadOnlyList<CommentReport>> ListCommentReportsForReporterAsync(
            Guid reporterUserId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CommentReport>>(CommentReports
                .Where(x => x.ReporterUserId == reporterUserId).OrderByDescending(x => x.CreatedAt).ToArray());

        public Task<IReadOnlyList<CatalogInformationReport>> ListCatalogReportsForReporterAsync(
            Guid reporterUserId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CatalogInformationReport>>(CatalogReports
                .Where(x => x.ReporterUserId == reporterUserId).OrderByDescending(x => x.CreatedAt).ToArray());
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
