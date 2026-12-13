using Rockpedia.Application.Auditing;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Auditing;

namespace Rockpedia.Application.Tests.Auditing;

public sealed class AuditAccessHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

    private static readonly ActorContext Admin =
        ActorContext.Admin("development-admin", Guid.CreateVersion7());

    private static readonly ActorContext Visitor =
        ActorContext.Visitor(Guid.CreateVersion7());

    private sealed class FakeStore : IAuditAccessStore
    {
        public List<AuditEvent> AuditEvents { get; } = [];
        public List<AccessLogEntry> AccessLogs { get; } = [];

        public Task<(IReadOnlyList<AuditEvent> Items, int TotalCount)> QueryAuditEventsAsync(
            AuditEventFilter filter, CancellationToken cancellationToken)
        {
            var filtered = Filter(filter).OrderByDescending(e => e.Sequence).ToList();
            return Task.FromResult<(IReadOnlyList<AuditEvent>, int)>((
                filtered.Skip((filter.Page - 1) * filter.PageSize)
                    .Take(filter.PageSize).ToList(),
                filtered.Count));
        }

        public Task<AuditEvent?> FindAuditEventAsync(
            Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(AuditEvents.FirstOrDefault(e => e.Id == id));

        public Task<IReadOnlyList<AuditEvent>> LoadAuditEventsAsync(
            AuditEventFilter filter, int limit, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AuditEvent>>(
                Filter(filter).OrderBy(e => e.Sequence).Take(limit).ToList());

        public Task AppendAccessLogAsync(
            AccessLogEntry entry, CancellationToken cancellationToken)
        {
            AccessLogs.Add(entry);
            return Task.CompletedTask;
        }

        public Task<(IReadOnlyList<AccessLogEntry> Items, int TotalCount)> QueryAccessLogsAsync(
            AccessLogFilter filter, CancellationToken cancellationToken)
        {
            var filtered = AccessLogs
                .Where(e => filter.StatusCode is null || e.StatusCode == filter.StatusCode)
                .OrderByDescending(e => e.OccurredAtUtc)
                .ToList();
            return Task.FromResult<(IReadOnlyList<AccessLogEntry>, int)>((
                filtered.Skip((filter.Page - 1) * filter.PageSize)
                    .Take(filter.PageSize).ToList(),
                filtered.Count));
        }

        public Task<AccessLogEntry?> FindAccessLogAsync(
            Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(AccessLogs.FirstOrDefault(e => e.Id == id));

        public Task<IReadOnlyList<AccessLogEntry>> LoadAccessLogsAsync(
            DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AccessLogEntry>>(
                AccessLogs.Where(e => e.OccurredAtUtc >= fromUtc && e.OccurredAtUtc <= toUtc)
                    .ToList());

        private IEnumerable<AuditEvent> Filter(AuditEventFilter filter) => AuditEvents
            .Where(e => filter.EntityType is null || e.EntityType == filter.EntityType)
            .Where(e => filter.EntityId is null || e.EntityId == filter.EntityId)
            .Where(e => filter.ActorId is null || e.ActorId == filter.ActorId)
            .Where(e => filter.Operation is null || e.Operation == filter.Operation);
    }

    private sealed class FakeUnitOfWork : ICatalogUnitOfWork
    {
        public List<AuditEntry> Committed { get; } = [];

        public Task CommitAsync(AuditEntry auditEntry, CancellationToken cancellationToken)
        {
            Committed.Add(auditEntry);
            return Task.CompletedTask;
        }

        public Task RecordFailedAttemptAsync(
            AuditEntry auditEntry, CancellationToken cancellationToken) =>
            CommitAsync(auditEntry, cancellationToken);
    }

    private static (FakeStore Store, FakeUnitOfWork UnitOfWork, Guid ArtistId) Fixture()
    {
        var store = new FakeStore();
        var artistId = Guid.CreateVersion7();
        var first = AuditEvent.Create(
            1, Now, AuditActorType.Admin, "development-admin",
            Guid.CreateVersion7(), "Artist", artistId, "create",
            beforeJson: null,
            afterJson: """{"name":"Black Sabbath","status":"draft","apiToken":"secret"}""",
            AuditOutcome.Succeeded, failureReason: null,
            AuditEvent.GenesisHash);
        var second = AuditEvent.Create(
            2, Now.AddMinutes(1), AuditActorType.Admin, "development-admin",
            Guid.CreateVersion7(), "Artist", artistId, "publish",
            beforeJson: """{"name":"Black Sabbath","status":"draft"}""",
            afterJson: """{"name":"Black Sabbath","status":"published"}""",
            AuditOutcome.Succeeded, failureReason: null,
            first.RowHash);
        store.AuditEvents.AddRange([first, second]);
        store.AccessLogs.Add(AccessLogEntry.Create(
            Now, "GET", "/api/catalog/artists", 200, 12,
            resolvedIp: "203.0.113.42",
            userAgent: "Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36"));
        store.AccessLogs.Add(AccessLogEntry.Create(
            Now, "POST", "/api/catalog/artists", 201, 30,
            actorType: "admin", actorId: "development-admin",
            resolvedIp: "203.0.113.42", userAgent: "TestAgent"));
        store.AccessLogs.Add(AccessLogEntry.Create(
            Now.AddDays(-1), "GET", "/api/catalog/titles/{id:guid}", 500, 90,
            resolvedIp: "2001:db8:85a3::8a2e:370:7334", userAgent: "TestAgent"));
        return (store, new FakeUnitOfWork(), artistId);
    }

    private static AuditQueryHandlers AuditHandlers(FakeStore store, FakeUnitOfWork uow) =>
        new(store, uow, new FixedTimeProvider(Now));

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public async Task Search_and_history_are_admin_only_and_filtered()
    {
        var (store, uow, artistId) = Fixture();
        var handlers = AuditHandlers(store, uow);

        var forbidden = await handlers.SearchAsync(
            Visitor, new AuditEventFilter(), CancellationToken.None);
        Assert.Equal(UseCaseStatus.Forbidden, forbidden.Status);

        var history = await handlers.GetHistoryAsync(
            Admin, "Artist", artistId, 1, 50, CancellationToken.None);
        Assert.True(history.IsSuccess);
        Assert.Equal(2, history.Value!.TotalCount);
        Assert.Equal(2, history.Value.Items[0].Sequence);
    }

    [Fact]
    public async Task Detail_diff_marks_changes_and_masks_secret_keys()
    {
        var (store, uow, _) = Fixture();
        var handlers = AuditHandlers(store, uow);

        var detail = await handlers.GetDetailAsync(
            Admin, store.AuditEvents[1].Id, CancellationToken.None);
        Assert.True(detail.IsSuccess);
        var status = detail.Value!.Diff.Single(f => f.Field == "status");
        Assert.True(status.Changed);
        Assert.Equal("draft", status.Before);
        Assert.Equal("published", status.After);

        var created = await handlers.GetDetailAsync(
            Admin, store.AuditEvents[0].Id, CancellationToken.None);
        Assert.Equal(
            "[redacted]",
            created.Value!.Diff.Single(f => f.Field == "apiToken").After);
    }

    [Fact]
    public async Task Integrity_verifies_chain_and_detects_tampering()
    {
        var (store, uow, artistId) = Fixture();
        var handlers = AuditHandlers(store, uow);

        var valid = await handlers.VerifyIntegrityAsync(Admin, CancellationToken.None);
        Assert.True(valid.Value!.IsValid);
        Assert.Equal(2, valid.Value.EventCount);
        Assert.Equal(store.AuditEvents[1].RowHash, valid.Value.CheckpointHash);

        // A row chaining from the wrong previous hash breaks the chain.
        store.AuditEvents.Add(AuditEvent.Create(
            3, Now.AddMinutes(2), AuditActorType.Admin, "development-admin",
            Guid.CreateVersion7(), "Artist", artistId, "update",
            null, "{}", AuditOutcome.Succeeded, null,
            AuditEvent.GenesisHash));
        var broken = await handlers.VerifyIntegrityAsync(Admin, CancellationToken.None);
        Assert.False(broken.Value!.IsValid);
        Assert.Equal(3, broken.Value.FirstBrokenSequence);
    }

    [Fact]
    public async Task Export_is_audit_logged_and_filter_bound()
    {
        var (store, uow, _) = Fixture();
        var handlers = AuditHandlers(store, uow);

        var export = await handlers.ExportAsync(
            Admin, new AuditEventFilter(Operation: "publish"), "csv",
            CancellationToken.None);
        Assert.True(export.IsSuccess);
        Assert.Equal(1, export.Value!.RowCount);
        Assert.Contains("publish", export.Value.Content);
        var logged = Assert.Single(uow.Committed);
        Assert.Equal("AuditExport", logged.EntityType);
        Assert.Equal("export", logged.Operation);

        var invalid = await handlers.ExportAsync(
            Admin, new AuditEventFilter(), "xml", CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, invalid.Status);
    }

    [Fact]
    public async Task Access_search_masks_and_reveal_is_audit_logged()
    {
        var (store, uow, _) = Fixture();
        var handlers = new AccessQueryHandlers(store, uow, new FixedTimeProvider(Now));

        var page = await handlers.SearchAsync(
            Admin, new AccessLogFilter(), CancellationToken.None);
        Assert.True(page.IsSuccess);
        Assert.Equal(3, page.Value!.TotalCount);
        Assert.Contains(page.Value.Items, item => item.MaskedIp == "203.0.*.*");
        Assert.Contains(page.Value.Items, item => item.MaskedIp == "2001:db8:…");
        Assert.DoesNotContain(
            page.Value.Items, item => item.MaskedUserAgent?.Contains("AppleWebKit") == true);

        var target = store.AccessLogs[0];
        var reveal = await handlers.RevealAsync(Admin, target.Id, CancellationToken.None);
        Assert.True(reveal.IsSuccess);
        Assert.Equal("203.0.113.42", reveal.Value!.ResolvedIp);
        var logged = Assert.Single(uow.Committed);
        Assert.Equal("AccessLog", logged.EntityType);
        Assert.Equal("reveal", logged.Operation);

        var forbidden = await handlers.RevealAsync(
            Visitor, target.Id, CancellationToken.None);
        Assert.Equal(UseCaseStatus.Forbidden, forbidden.Status);
    }

    [Fact]
    public async Task Statistics_aggregate_by_day_path_and_status()
    {
        var (store, uow, _) = Fixture();
        var handlers = new AccessQueryHandlers(store, uow, new FixedTimeProvider(Now));

        var statistics = await handlers.StatisticsAsync(
            Admin, null, null, CancellationToken.None);
        Assert.True(statistics.IsSuccess);
        Assert.Equal(3, statistics.Value!.TotalRequests);
        Assert.Equal(1, statistics.Value.ServerErrorRequests);
        Assert.Equal(2, statistics.Value.ByDay.Count);
        Assert.Equal(
            "/api/catalog/artists",
            statistics.Value.TopPaths[0].PathTemplate);
        Assert.Equal(2, statistics.Value.TopPaths[0].Requests);
    }
}
