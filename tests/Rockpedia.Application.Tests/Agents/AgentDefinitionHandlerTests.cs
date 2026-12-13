using Rockpedia.Application.Agents;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Ingestion;

namespace Rockpedia.Application.Tests.Agents;

public sealed class AgentDefinitionHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeAgentDefinitionStore _store = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly AgentDefinitionHandlers _handlers;
    private readonly ActorContext _admin =
        ActorContext.Admin("admin-1", Guid.CreateVersion7());
    private readonly ActorContext _visitor =
        ActorContext.Visitor(Guid.CreateVersion7());

    public AgentDefinitionHandlerTests()
    {
        _handlers = new AgentDefinitionHandlers(
            _store, _unitOfWork, new FixedTimeProvider(Now));
    }

    [Fact]
    public async Task List_SeedsFourAgents_Idempotently()
    {
        var first = await _handlers.HandleAsync(
            new ListAgentDefinitionsQuery(_admin), CancellationToken.None);
        Assert.True(first.IsSuccess);
        Assert.Equal(4, first.Value!.Count);
        Assert.Contains(first.Value, agent =>
            agent.Key == "artist-research" && agent.Target == "artist" &&
            agent.CurrentVersion == 1 && agent.IsActive);

        var second = await _handlers.HandleAsync(
            new ListAgentDefinitionsQuery(_admin), CancellationToken.None);
        Assert.Equal(4, second.Value!.Count);
        Assert.Equal(4, _store.Definitions.Count);
        Assert.Equal(4, _store.Versions.Count);
    }

    [Fact]
    public async Task ListAndGet_VisitorForbidden()
    {
        var list = await _handlers.HandleAsync(
            new ListAgentDefinitionsQuery(_visitor), CancellationToken.None);
        Assert.Equal(UseCaseStatus.Forbidden, list.Status);

        var get = await _handlers.HandleAsync(
            new GetAgentDefinitionQuery(_visitor, "artist-research"),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Forbidden, get.Status);
        Assert.Empty(_store.Definitions);
    }

    [Fact]
    public async Task Get_ReturnsCurrentMarkdownAndHistory()
    {
        var detail = await _handlers.HandleAsync(
            new GetAgentDefinitionQuery(_admin, "artist-research"),
            CancellationToken.None);
        Assert.True(detail.IsSuccess);
        Assert.Contains("official member", detail.Value!.Current.MarkdownContent);
        Assert.Single(detail.Value.History);
        Assert.Equal("seed", detail.Value.Current.CreatedBy);

        var missing = await _handlers.HandleAsync(
            new GetAgentDefinitionQuery(_admin, "no-such-agent"),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.NotFound, missing.Status);
    }

    [Fact]
    public async Task Save_CreatesNewVersion_AndAuditsHashOnly()
    {
        var detail = await _handlers.HandleAsync(
            new GetAgentDefinitionQuery(_admin, "artist-research"),
            CancellationToken.None);
        var refined = detail.Value!.Current.MarkdownContent +
                      "\n\n## Refinement\n\nPrefer liner notes over Wikipedia.\n";

        var saved = await _handlers.HandleAsync(
            new SaveAgentDefinitionVersionCommand(
                _admin, "artist-research", ExpectedVersion: 1, refined,
                "Prefer liner notes."),
            CancellationToken.None);
        Assert.True(saved.IsSuccess);
        Assert.Equal(2, saved.Value!.Current.VersionNumber);
        Assert.Equal(2, saved.Value.History.Count);
        Assert.Equal("admin-1", saved.Value.Current.CreatedBy);

        var entry = Assert.Single(_unitOfWork.Committed);
        Assert.Equal(nameof(AgentDefinition), entry.EntityType);
        Assert.Equal("save_version", entry.Operation);
        Assert.DoesNotContain("Prefer liner notes over Wikipedia", entry.AfterJson);
        Assert.Contains(saved.Value.Current.ContentHash, entry.AfterJson);

        var versionOne = await _handlers.HandleAsync(
            new GetAgentDefinitionVersionQuery(_admin, "artist-research", 1),
            CancellationToken.None);
        Assert.True(versionOne.IsSuccess);
        Assert.DoesNotContain(
            "Prefer liner notes", versionOne.Value!.MarkdownContent);
    }

    [Fact]
    public async Task Save_StaleExpectedVersion_Conflict()
    {
        var detail = await _handlers.HandleAsync(
            new GetAgentDefinitionQuery(_admin, "song-research"),
            CancellationToken.None);
        var refined = detail.Value!.Current.MarkdownContent + "\nExtra rule.\n";
        var saved = await _handlers.HandleAsync(
            new SaveAgentDefinitionVersionCommand(
                _admin, "song-research", 1, refined, null),
            CancellationToken.None);
        Assert.True(saved.IsSuccess);

        var stale = await _handlers.HandleAsync(
            new SaveAgentDefinitionVersionCommand(
                _admin, "song-research", 1, refined + "More.\n", null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, stale.Status);
    }

    [Fact]
    public async Task Save_UnchangedOrBlank_ValidationFailed()
    {
        var detail = await _handlers.HandleAsync(
            new GetAgentDefinitionQuery(_admin, "title-research"),
            CancellationToken.None);
        var unchanged = await _handlers.HandleAsync(
            new SaveAgentDefinitionVersionCommand(
                _admin, "title-research", 1,
                detail.Value!.Current.MarkdownContent, null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, unchanged.Status);

        var blank = await _handlers.HandleAsync(
            new SaveAgentDefinitionVersionCommand(
                _admin, "title-research", 1, "   ", null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, blank.Status);
    }

    [Fact]
    public async Task DeactivateAndActivate_Audited()
    {
        var deactivated = await _handlers.HandleAsync(
            new DeactivateAgentDefinitionCommand(_admin, "person-research"),
            CancellationToken.None);
        Assert.True(deactivated.IsSuccess);
        Assert.False(deactivated.Value!.IsActive);

        var activated = await _handlers.HandleAsync(
            new ActivateAgentDefinitionCommand(_admin, "person-research"),
            CancellationToken.None);
        Assert.True(activated.Value!.IsActive);
        Assert.Equal(
            ["deactivate", "activate"],
            _unitOfWork.Committed.Select(entry => entry.Operation));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeAgentDefinitionStore : IAgentDefinitionStore
    {
        public List<AgentDefinition> Definitions { get; } = [];
        public List<AgentDefinitionVersion> Versions { get; } = [];

        public Task EnsureSeededAsync(
            IReadOnlyList<AgentSeed> seeds, DateTimeOffset now,
            CancellationToken cancellationToken)
        {
            foreach (var seed in seeds.Where(seed =>
                         Definitions.All(d => d.Key != seed.Key)))
            {
                var definition = AgentDefinition.Create(
                    seed.Key, seed.Name, seed.Target, now);
                Definitions.Add(definition);
                Versions.Add(AgentDefinitionVersion.Create(
                    definition.Id, 1, seed.MarkdownContent, "seed",
                    "Initial definition.", now));
            }

            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<AgentDefinition>> ListAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AgentDefinition>>(
                Definitions.OrderBy(d => d.Name).ToList());

        public Task<AgentDefinition?> FindByKeyAsync(
            string key, CancellationToken cancellationToken) =>
            Task.FromResult(Definitions.FirstOrDefault(
                d => d.Key == key.Trim().ToLowerInvariant()));

        public Task<AgentDefinitionVersion?> FindVersionAsync(
            Guid agentDefinitionId, int versionNumber,
            CancellationToken cancellationToken) =>
            Task.FromResult(Versions.FirstOrDefault(version =>
                version.AgentDefinitionId == agentDefinitionId &&
                version.VersionNumber == versionNumber));

        public Task<IReadOnlyList<AgentDefinitionVersion>> ListVersionsAsync(
            Guid agentDefinitionId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AgentDefinitionVersion>>(Versions
                .Where(version => version.AgentDefinitionId == agentDefinitionId)
                .OrderBy(version => version.VersionNumber)
                .ToList());

        public void AddVersion(AgentDefinitionVersion version) =>
            Versions.Add(version);
    }

    private sealed class FakeUnitOfWork : ICatalogUnitOfWork
    {
        public List<AuditEntry> Committed { get; } = [];

        public Task CommitAsync(
            AuditEntry auditEntry, CancellationToken cancellationToken)
        {
            Committed.Add(auditEntry);
            return Task.CompletedTask;
        }

        public Task RecordFailedAttemptAsync(
            AuditEntry auditEntry, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}
