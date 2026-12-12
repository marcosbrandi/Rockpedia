using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Rockpedia.Application.Artists;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Auditing;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

/// <summary>
/// Artist use cases against the real EF store and unit of work (in-memory
/// provider): mutations and Q9 audit events commit together, the audit
/// chain is sequential and hash-valid, and public visibility holds.
/// </summary>
public sealed class ArtistUseCaseIntegrationTests
{
    private static readonly ActorContext Admin =
        ActorContext.Admin("admin-1", Guid.CreateVersion7());

    private static CatalogDbContext CreateContext() => new(
        new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.CreateVersion7().ToString())
            .Options);

    [Fact]
    public async Task CreatePublishSearch_CommitsAuditChainAndVisibility()
    {
        await using var dbContext = CreateContext();
        var commands = new ArtistCommandHandlers(
            new ArtistStore(dbContext), new CatalogUnitOfWork(dbContext), TimeProvider.System);
        var queries = new ArtistQueryHandlers(new ArtistStore(dbContext));

        var created = await commands.HandleAsync(
            new CreateArtistCommand(Admin, "Black Sabbath"), CancellationToken.None);
        Assert.True(created.IsSuccess);

        var publicBeforePublish = await queries.HandleAsync(
            new SearchArtistsQuery(null, "Sabbath", 1, 10), CancellationToken.None);
        Assert.Equal(0, publicBeforePublish.Value!.TotalCount);

        var published = await commands.HandleAsync(
            new PublishArtistCommand(Admin, created.Value!.Id), CancellationToken.None);
        Assert.True(published.IsSuccess);
        Assert.Equal("published", published.Value!.Status);

        var publicAfterPublish = await queries.HandleAsync(
            new SearchArtistsQuery(null, "sabbath", 1, 10), CancellationToken.None);
        Assert.Equal(1, publicAfterPublish.Value!.TotalCount);

        var auditEvents = await dbContext.AuditEvents
            .AsNoTracking()
            .OrderBy(auditEvent => auditEvent.Sequence)
            .ToListAsync();
        Assert.Equal(2, auditEvents.Count);
        Assert.Equal([1L, 2L], auditEvents.Select(auditEvent => auditEvent.Sequence));
        Assert.Equal(AuditEvent.GenesisHash, auditEvents[0].PreviousHash);
        Assert.Equal(auditEvents[0].RowHash, auditEvents[1].PreviousHash);
        Assert.All(auditEvents, auditEvent => Assert.True(auditEvent.HasValidRowHash()));
        Assert.All(auditEvents, auditEvent =>
            Assert.Equal(AuditOutcome.Succeeded, auditEvent.Outcome));
    }

    [Fact]
    public async Task FailedAttempt_IsAuditLoggedWithoutMutating()
    {
        await using var dbContext = CreateContext();
        var commands = new ArtistCommandHandlers(
            new ArtistStore(dbContext), new CatalogUnitOfWork(dbContext), TimeProvider.System);

        var created = await commands.HandleAsync(
            new CreateArtistCommand(Admin, "Rainbow"), CancellationToken.None);
        var archived = await commands.HandleAsync(
            new ArchiveArtistCommand(Admin, created.Value!.Id), CancellationToken.None);

        Assert.Equal(UseCaseStatus.ValidationFailed, archived.Status);
        var auditEvents = await dbContext.AuditEvents
            .AsNoTracking()
            .OrderBy(auditEvent => auditEvent.Sequence)
            .ToListAsync();
        Assert.Equal(2, auditEvents.Count);
        Assert.Equal(AuditOutcome.Failed, auditEvents[1].Outcome);
        Assert.Equal("archive", auditEvents[1].Operation);
        Assert.All(auditEvents, auditEvent => Assert.True(auditEvent.HasValidRowHash()));

        var artist = await dbContext.Artists.AsNoTracking().SingleAsync();
        Assert.Equal("draft", artist.Status.ToString().ToLowerInvariant());
    }

    [Fact]
    public void Model_MapsXminConcurrencyTokenOnCatalogTables()
    {
        using var dbContext = CreateContext();
        var designTimeModel = dbContext.GetService<
            Microsoft.EntityFrameworkCore.Metadata.IDesignTimeModel>().Model;

        foreach (var entityName in new[]
                 {
                     "Rockpedia.Domain.Catalog.Artist",
                     "Rockpedia.Domain.Catalog.LineUp",
                     "Rockpedia.Domain.Catalog.Title",
                     "Rockpedia.Domain.Catalog.Song",
                     "Rockpedia.Domain.Catalog.TitleSong",
                     "Rockpedia.Domain.Catalog.TitleType",
                 })
        {
            var entityType = designTimeModel.FindEntityType(entityName);
            Assert.NotNull(entityType);
            var xmin = entityType!.FindProperty("xmin");
            Assert.NotNull(xmin);
            Assert.True(xmin!.IsConcurrencyToken);
        }
    }
}
