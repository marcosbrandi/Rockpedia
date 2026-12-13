using Rockpedia.Application.Artists;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Catalog;

namespace Rockpedia.Application.Tests.Artists;

public sealed class ArtistHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 21, 0, 0, TimeSpan.Zero);
    private static readonly ActorContext Admin = ActorContext.Admin("admin-1", Guid.CreateVersion7());
    private static readonly ActorContext Visitor = ActorContext.Visitor(Guid.CreateVersion7());

    private readonly FakeArtistStore _store = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly ArtistCommandHandlers _commands;
    private readonly ArtistQueryHandlers _queries;

    public ArtistHandlerTests()
    {
        _commands = new ArtistCommandHandlers(_store, _unitOfWork, new FixedTimeProvider(Now));
        _queries = new ArtistQueryHandlers(_store);
    }

    [Fact]
    public async Task Create_AsAdmin_CreatesDraftAndAudits()
    {
        var result = await _commands.HandleAsync(
            new CreateArtistCommand(Admin, "Black Sabbath"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("draft", result.Value!.Status);
        var audit = Assert.Single(_unitOfWork.Committed);
        Assert.Equal("create", audit.Operation);
        Assert.Equal(AuditOutcome.Succeeded, audit.Outcome);
        Assert.Null(audit.BeforeJson);
        Assert.Contains("Black Sabbath", audit.AfterJson);
    }

    [Fact]
    public async Task Create_AsVisitor_IsForbidden()
    {
        var result = await _commands.HandleAsync(
            new CreateArtistCommand(Visitor, "Black Sabbath"), CancellationToken.None);

        Assert.Equal(UseCaseStatus.Forbidden, result.Status);
        Assert.Empty(_store.Artists);
    }

    [Fact]
    public async Task Create_WithBlankName_FailsValidation()
    {
        var result = await _commands.HandleAsync(
            new CreateArtistCommand(Admin, "  "), CancellationToken.None);

        Assert.Equal(UseCaseStatus.ValidationFailed, result.Status);
    }

    [Fact]
    public async Task Publish_ThenArchive_ThenRepublish_FollowsLifecycle()
    {
        var created = await _commands.HandleAsync(
            new CreateArtistCommand(Admin, "Deep Purple"), CancellationToken.None);
        var artistId = created.Value!.Id;

        var published = await _commands.HandleAsync(
            new PublishArtistCommand(Admin, artistId), CancellationToken.None);
        var archived = await _commands.HandleAsync(
            new ArchiveArtistCommand(Admin, artistId), CancellationToken.None);
        var republished = await _commands.HandleAsync(
            new RepublishArtistCommand(Admin, artistId), CancellationToken.None);

        Assert.Equal("published", published.Value!.Status);
        Assert.Equal("archived", archived.Value!.Status);
        Assert.Equal("published", republished.Value!.Status);
        Assert.Equal(Now, republished.Value.FirstPublishedAt);
        Assert.Equal(
            ["create", "publish", "archive", "republish"],
            _unitOfWork.Committed.Select(entry => entry.Operation));
    }

    [Fact]
    public async Task Archive_Draft_FailsValidationAndRecordsFailedAttempt()
    {
        var created = await _commands.HandleAsync(
            new CreateArtistCommand(Admin, "Uriah Heep"), CancellationToken.None);

        var result = await _commands.HandleAsync(
            new ArchiveArtistCommand(Admin, created.Value!.Id), CancellationToken.None);

        Assert.Equal(UseCaseStatus.ValidationFailed, result.Status);
        var failed = Assert.Single(_unitOfWork.FailedAttempts);
        Assert.Equal("archive", failed.Operation);
        Assert.Equal(AuditOutcome.Failed, failed.Outcome);
    }

    [Fact]
    public async Task SoftDelete_ThenRestore_ReturnsToPreviousStatus()
    {
        var created = await _commands.HandleAsync(
            new CreateArtistCommand(Admin, "Led Zeppelin"), CancellationToken.None);
        var artistId = created.Value!.Id;
        await _commands.HandleAsync(new PublishArtistCommand(Admin, artistId), CancellationToken.None);

        var deleted = await _commands.HandleAsync(
            new SoftDeleteArtistCommand(Admin, artistId), CancellationToken.None);
        var publicView = await _queries.HandleAsync(
            new GetArtistQuery(null, artistId), CancellationToken.None);
        var restored = await _commands.HandleAsync(
            new RestoreArtistCommand(Admin, artistId), CancellationToken.None);

        Assert.True(deleted.Value!.IsDeleted);
        Assert.Equal(UseCaseStatus.NotFound, publicView.Status);
        Assert.False(restored.Value!.IsDeleted);
        Assert.Equal("published", restored.Value.Status);
    }

    [Fact]
    public async Task Get_Draft_IsHiddenFromPublicButVisibleToAdmin()
    {
        var created = await _commands.HandleAsync(
            new CreateArtistCommand(Admin, "Rainbow"), CancellationToken.None);

        var publicView = await _queries.HandleAsync(
            new GetArtistQuery(null, created.Value!.Id), CancellationToken.None);
        var adminView = await _queries.HandleAsync(
            new GetArtistQuery(Admin, created.Value.Id), CancellationToken.None);

        Assert.Equal(UseCaseStatus.NotFound, publicView.Status);
        Assert.True(adminView.IsSuccess);
    }

    [Fact]
    public async Task Search_PublicSeesOnlyPublished_AdminSeesAll()
    {
        var draft = await _commands.HandleAsync(
            new CreateArtistCommand(Admin, "Draft Band"), CancellationToken.None);
        var published = await _commands.HandleAsync(
            new CreateArtistCommand(Admin, "Published Band"), CancellationToken.None);
        await _commands.HandleAsync(
            new PublishArtistCommand(Admin, published.Value!.Id), CancellationToken.None);
        _ = draft;

        var publicSearch = await _queries.HandleAsync(
            new SearchArtistsQuery(null, "Band", 1, 10), CancellationToken.None);
        var adminSearch = await _queries.HandleAsync(
            new SearchArtistsQuery(Admin, "Band", 1, 10), CancellationToken.None);

        Assert.Equal(1, publicSearch.Value!.TotalCount);
        Assert.Equal(2, adminSearch.Value!.TotalCount);
    }

    [Fact]
    public async Task Get_Archived_IsHiddenFromUserButVisibleToAdmin()
    {
        var created = await _commands.HandleAsync(
            new CreateArtistCommand(Admin, "Judas Priest"), CancellationToken.None);
        var artistId = created.Value!.Id;
        await _commands.HandleAsync(
            new PublishArtistCommand(Admin, artistId), CancellationToken.None);
        await _commands.HandleAsync(
            new ArchiveArtistCommand(Admin, artistId), CancellationToken.None);

        var user = ActorContext.User(
            Guid.CreateVersion7(), "user-1", Guid.CreateVersion7());
        var userView = await _queries.HandleAsync(
            new GetArtistQuery(user, artistId), CancellationToken.None);
        var adminView = await _queries.HandleAsync(
            new GetArtistQuery(Admin, artistId), CancellationToken.None);
        var adminSearch = await _queries.HandleAsync(
            new SearchArtistsQuery(Admin, "Priest", 1, 10), CancellationToken.None);
        var userSearch = await _queries.HandleAsync(
            new SearchArtistsQuery(user, "Priest", 1, 10), CancellationToken.None);

        Assert.Equal(UseCaseStatus.NotFound, userView.Status);
        Assert.True(adminView.IsSuccess);
        Assert.Equal("archived", adminView.Value!.Status);
        Assert.Equal(1, adminSearch.Value!.TotalCount);
        Assert.Equal(0, userSearch.Value!.TotalCount);
    }

    [Fact]
    public async Task Get_SoftDeleted_IsHiddenEvenFromAdmin()
    {
        var created = await _commands.HandleAsync(
            new CreateArtistCommand(Admin, "Motorhead"), CancellationToken.None);
        await _commands.HandleAsync(
            new SoftDeleteArtistCommand(Admin, created.Value!.Id),
            CancellationToken.None);

        var adminView = await _queries.HandleAsync(
            new GetArtistQuery(Admin, created.Value.Id), CancellationToken.None);
        var adminSearch = await _queries.HandleAsync(
            new SearchArtistsQuery(Admin, "Motorhead", 1, 10),
            CancellationToken.None);

        Assert.Equal(UseCaseStatus.NotFound, adminView.Status);
        Assert.Equal(0, adminSearch.Value!.TotalCount);
    }

    [Fact]
    public async Task Search_WithInvalidPage_FailsValidation()
    {
        var result = await _queries.HandleAsync(
            new SearchArtistsQuery(null, null, 0, 10), CancellationToken.None);

        Assert.Equal(UseCaseStatus.ValidationFailed, result.Status);
    }

    [Fact]
    public async Task DescriptiveFields_CreateUpdateAndAuditByLengthOnly()
    {
        var created = await _commands.HandleAsync(
            new CreateArtistCommand(
                Admin, "Black Sabbath",
                OriginCountryCode: "gb", OriginCity: "Birmingham",
                FormedDate: new PartialDateInput("1968"),
                Biography: "A long biography that must not enter the audit log."),
            CancellationToken.None);

        Assert.True(created.IsSuccess);
        Assert.Equal("GB", created.Value!.OriginCountryCode);
        Assert.Equal("1968", created.Value.FormedDate!.Value);
        var createAudit = Assert.Single(_unitOfWork.Committed);
        Assert.Contains("biographyLength", createAudit.AfterJson);
        Assert.DoesNotContain("long biography", createAudit.AfterJson);

        var updated = await _commands.HandleAsync(
            new UpdateArtistDetailsCommand(
                Admin, created.Value.Id, null, null,
                new PartialDateInput("1975"), new PartialDateInput("1968"), null),
            CancellationToken.None);

        Assert.True(updated.IsSuccess);
        Assert.True(updated.Value!.HasChronologyWarning);
        Assert.Null(updated.Value.Biography);
        Assert.Equal("update_details", _unitOfWork.Committed[1].Operation);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeArtistStore : IArtistStore
    {
        public List<Artist> Artists { get; } = [];

        public Task<Artist?> FindByIdAsync(
            Guid artistId, bool includeDeleted, CancellationToken cancellationToken) =>
            Task.FromResult(Artists.FirstOrDefault(artist =>
                artist.Id == artistId && (includeDeleted || !artist.IsDeleted)));

        public void Add(Artist artist) => Artists.Add(artist);

        public Task<(IReadOnlyList<Artist> Items, int TotalCount)> SearchAsync(
            string? searchTerm, bool includeUnpublished, int page, int pageSize,
            CancellationToken cancellationToken)
        {
            var query = Artists.Where(artist => !artist.IsDeleted);
            if (!includeUnpublished)
            {
                query = query.Where(artist =>
                    artist.Status == Domain.Common.CatalogStatus.Published);
            }

            if (searchTerm is not null)
            {
                query = query.Where(artist =>
                    artist.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase));
            }

            var ordered = query.OrderBy(artist => artist.Name).ToList();
            IReadOnlyList<Artist> items = ordered
                .Skip((page - 1) * pageSize).Take(pageSize).ToList();
            return Task.FromResult((items, ordered.Count));
        }
    }

    private sealed class FakeUnitOfWork : ICatalogUnitOfWork
    {
        public List<AuditEntry> Committed { get; } = [];
        public List<AuditEntry> FailedAttempts { get; } = [];

        public Task CommitAsync(AuditEntry auditEntry, CancellationToken cancellationToken)
        {
            Committed.Add(auditEntry);
            return Task.CompletedTask;
        }

        public Task RecordFailedAttemptAsync(
            AuditEntry auditEntry, CancellationToken cancellationToken)
        {
            FailedAttempts.Add(auditEntry);
            return Task.CompletedTask;
        }
    }
}
