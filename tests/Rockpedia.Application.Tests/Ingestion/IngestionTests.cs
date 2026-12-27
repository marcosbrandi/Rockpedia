using System.Text.Json.Nodes;
using Rockpedia.Application.Agents;
using Rockpedia.Application.Common;
using Rockpedia.Application.Ingestion;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Ingestion;

namespace Rockpedia.Application.Tests.Ingestion;

public sealed class IngestionTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);
    private readonly ActorContext _admin =
        ActorContext.Admin("admin-1", Guid.CreateVersion7());
    private readonly FakeIngestionStore _store = new();
    private readonly FakeAgentStore _agentStore = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly IngestionLlmOptions _configured =
        new("https://ai-gateway.example/v1", "test-key", "test-model");

    private IngestionHandlers Handlers(IngestionLlmOptions? options = null) => new(
        _store, _agentStore, _unitOfWork, options ?? _configured,
        new FixedTimeProvider(Now));

    private IngestionExecutionService Execution(
        IIngestionLlmClient llm, IngestionLlmOptions? options = null) => new(
        _store, _agentStore, llm, new FakeFetcher(), options ?? _configured,
        new FixedTimeProvider(Now));

    [Fact]
    public void Validator_RejectsMissingSourceAndUnknownKind()
    {
        Assert.Throws<DomainException>(() => IngestionProposalValidator.Validate(
            """{"items":[{"clientRef":"a","kind":"song","summary":"S","payload":{"name":"X"}}]}"""));
        Assert.Throws<DomainException>(() => IngestionProposalValidator.Validate(
            """{"items":[{"clientRef":"a","kind":"album","summary":"S","payload":{},"source":{"url":"https://example.com"}}]}"""));
        Assert.Throws<DomainException>(() =>
            IngestionProposalValidator.Validate("not json"));
    }

    [Fact]
    public async Task Start_Unconfigured_FailsClosed()
    {
        var result = await Handlers(new IngestionLlmOptions(null, null, null))
            .HandleAsync(new StartIngestionRunCommand(
                _admin, "artist-research", "artist", Guid.CreateVersion7(), "Rush"),
                CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, result.Status);
        Assert.Contains("Ingestion:LlmBaseUrl", result.Error);
        Assert.Empty(_store.Runs);
    }

    [Fact]
    public async Task Execute_ToolCallThenProposal_MarksDuplicateAndCompletes()
    {
        var artist = Artist.Create("Rush", Now);
        _store.Artists.Add(artist);
        var existingPerson = Person.Create("Geddy Lee", null, Now);
        _store.Persons.Add(existingPerson);
        var run = await StartAsync(artist);

        var llm = new FakeLlmClient(
            new JsonObject
            {
                ["role"] = "assistant",
                ["tool_calls"] = new JsonArray(new JsonObject
                {
                    ["id"] = "call-1", ["type"] = "function",
                    ["function"] = new JsonObject
                    {
                        ["name"] = "catalog_search",
                        ["arguments"] = """{"entityType":"person","searchTerm":"Geddy Lee"}""",
                    },
                }),
            },
            Assistant(ProposalJson));
        await Execution(llm).ExecuteAsync(run.Id, CancellationToken.None);

        var detail = await Handlers().HandleAsync(
            new GetIngestionRunQuery(_admin, run.Id), CancellationToken.None);
        Assert.True(detail.IsSuccess);
        Assert.Equal("completed", detail.Value!.Run.Status);
        Assert.Contains(detail.Value.Events,
            e => e.Message.Contains("Searching catalog"));
        var personItem = detail.Value.Items.Single(i => i.Kind == "person");
        Assert.Equal(existingPerson.Id, personItem.DuplicateOfId);
        Assert.All(detail.Value.Items, i => Assert.Equal("pending", i.Status));
        // Agent never writes the catalog.
        Assert.Empty(_store.Titles);
        Assert.Single(_store.Persons);
    }

    [Fact]
    public async Task Execute_BatchesDuplicateSearchesByEntityTypeAndPreservesSearchTerms()
    {
        var artist = Artist.Create("Rush", Now);
        _store.Artists.Add(artist);
        var geddy = Person.Create("Geddy Lee", null, Now);
        var alex = Person.Create("Alex Lifeson", null, Now);
        _store.Persons.AddRange([geddy, alex]);
        _store.Titles.Add(Title.Create(
            artist.Id, Guid.CreateVersion7(), "Moving Pictures", Now));
        var song = Song.Create("Tom Sawyer", Now);
        _store.Songs.Add(song);
        var run = await StartAsync(artist);

        await Execution(new FakeLlmClient(Assistant(BatchDuplicateProposalJson)))
            .ExecuteAsync(run.Id, CancellationToken.None);

        var detail = await Handlers().HandleAsync(
            new GetIngestionRunQuery(_admin, run.Id), CancellationToken.None);
        Assert.True(detail.IsSuccess);
        Assert.Equal(geddy.Id,
            detail.Value!.Items.Single(item => item.ClientRef == "geddy").DuplicateOfId);
        Assert.Equal(geddy.Id,
            detail.Value.Items.Single(item => item.ClientRef == "geddy-repeat").DuplicateOfId);
        Assert.Equal(alex.Id,
            detail.Value.Items.Single(item => item.ClientRef == "alex").DuplicateOfId);
        Assert.Null(detail.Value.Items.Single(item => item.ClientRef == "lowercase").DuplicateOfId);
        Assert.NotNull(detail.Value.Items.Single(item => item.ClientRef == "moving").DuplicateOfId);
        Assert.Equal(song.Id,
            detail.Value.Items.Single(item => item.ClientRef == "tom").DuplicateOfId);

        Assert.Equal(3, _store.BatchSearchCalls.Count);
        var personSearch = Assert.Single(
            _store.BatchSearchCalls.Where(call => call.EntityType == "person"));
        Assert.Equal(
            new[] { "Geddy Lee", "Alex Lifeson", "geddy lee" },
            personSearch.SearchTerms);
        Assert.Single(_store.BatchSearchCalls.Where(call => call.EntityType == "title"));
        Assert.Single(_store.BatchSearchCalls.Where(call => call.EntityType == "song"));
    }

    [Fact]
    public async Task Execute_InvalidProposal_FailsRunWithReason()
    {
        var artist = Artist.Create("Rush", Now);
        _store.Artists.Add(artist);
        var run = await StartAsync(artist);
        await Execution(new FakeLlmClient(Assistant("""{"items":[{"clientRef":"a"}]}""")))
            .ExecuteAsync(run.Id, CancellationToken.None);
        var detail = await Handlers().HandleAsync(
            new GetIngestionRunQuery(_admin, run.Id), CancellationToken.None);
        Assert.Equal("failed", detail.Value!.Run.Status);
        Assert.NotNull(detail.Value.Run.Error);
        Assert.Empty(detail.Value.Items);
    }

    [Fact]
    public async Task Promote_SelectedOnly_DraftRecordsSourceEvidenceAndIdempotent()
    {
        var artist = Artist.Create("Rush", Now);
        _store.Artists.Add(artist);
        _store.TitleTypes.Add(TitleType.CreateFromSeed(
            TitleType.Seeds.Single(s => s.Code == "album"), Now));
        _store.Roles.Add(Role.Create("lead vocals", RoleCategory.Performance, null, 1, Now));
        var run = await StartAsync(artist);
        await Execution(new FakeLlmClient(Assistant(ProposalJson)))
            .ExecuteAsync(run.Id, CancellationToken.None);
        var detail = (await Handlers().HandleAsync(
            new GetIngestionRunQuery(_admin, run.Id), CancellationToken.None)).Value!;
        // Uncheck the title; keep details, person, line-up and member.
        var selected = detail.Items.Where(i => i.Kind != "title")
            .Select(i => i.Id).ToList();

        var promoted = await Handlers().HandleAsync(
            new PromoteIngestionRunCommand(_admin, run.Id, selected),
            CancellationToken.None);
        Assert.True(promoted.IsSuccess, promoted.Error);
        Assert.Equal("promoted", promoted.Value!.Run.Status);
        Assert.Equal("rejected",
            promoted.Value.Items.Single(i => i.Kind == "title").Status);
        Assert.Empty(_store.Titles);
        var person = Assert.Single(_store.Persons);
        Assert.Equal(CatalogStatus.Draft, person.Status);
        Assert.Single(_store.LineUps);
        Assert.Single(_store.Members);
        Assert.Single(_store.MemberRoles);
        Assert.Single(_store.Sources);
        var evidence = Assert.Single(_store.EvidenceRows);
        Assert.Equal(EvidenceTargetType.LineUpMember, evidence.TargetType);
        Assert.Equal("GB", artist.OriginCountryCode);
        Assert.Contains(_unitOfWork.Committed,
            e => e.Operation == "promote" && e.AfterJson!.Contains(run.Id.ToString()));

        // Idempotent retry: no duplicates created.
        var retry = await Handlers().HandleAsync(
            new PromoteIngestionRunCommand(_admin, run.Id, selected),
            CancellationToken.None);
        Assert.True(retry.IsSuccess, retry.Error);
        Assert.Single(_store.Persons);
        Assert.Single(_store.Members);
        Assert.Single(_store.EvidenceRows);
    }

    [Fact]
    public async Task Cancel_RejectsItemsAndPromotesNothing()
    {
        var artist = Artist.Create("Rush", Now);
        _store.Artists.Add(artist);
        var run = await StartAsync(artist);
        await Execution(new FakeLlmClient(Assistant(ProposalJson)))
            .ExecuteAsync(run.Id, CancellationToken.None);
        var cancelled = await Handlers().HandleAsync(
            new CancelIngestionRunCommand(_admin, run.Id), CancellationToken.None);
        Assert.True(cancelled.IsSuccess);
        Assert.Equal("cancelled", cancelled.Value!.Run.Status);
        Assert.All(cancelled.Value.Items, i => Assert.Equal("rejected", i.Status));
        Assert.Empty(_store.Persons);
    }

    private async Task<IngestionRunResult> StartAsync(Artist artist)
    {
        var result = await Handlers().HandleAsync(
            new StartIngestionRunCommand(
                _admin, "artist-research", "artist", artist.Id, artist.Name),
            CancellationToken.None);
        Assert.True(result.IsSuccess, result.Error);
        return result.Value!;
    }

    private static JsonObject Assistant(string content) => new()
    {
        ["role"] = "assistant", ["content"] = content,
    };

    private const string BatchDuplicateProposalJson = """
        {"items":[
          {"clientRef":"geddy","kind":"person","summary":"Geddy Lee",
           "payload":{"birthName":"Geddy Lee"},
           "source":{"title":"Example","url":"https://example.com/geddy","accessedDate":"2026-12-13"},
           "confidence":"high"},
          {"clientRef":"geddy-repeat","kind":"person","summary":"Geddy Lee again",
           "payload":{"birthName":"Geddy Lee"},
           "source":{"title":"Example","url":"https://example.com/geddy-repeat","accessedDate":"2026-12-13"},
           "confidence":"high"},
          {"clientRef":"alex","kind":"person","summary":"Alex Lifeson",
           "payload":{"birthName":"Alex Lifeson"},
           "source":{"title":"Example","url":"https://example.com/alex","accessedDate":"2026-12-13"},
           "confidence":"high"},
          {"clientRef":"lowercase","kind":"person","summary":"lowercase variant",
           "payload":{"birthName":"geddy lee"},
           "source":{"title":"Example","url":"https://example.com/lowercase","accessedDate":"2026-12-13"},
           "confidence":"medium"},
          {"clientRef":"moving","kind":"title","summary":"Moving Pictures",
           "payload":{"name":"Moving Pictures","titleTypeCode":"album"},
           "source":{"title":"Example","url":"https://example.com/moving","accessedDate":"2026-12-13"},
           "confidence":"high"},
          {"clientRef":"tom","kind":"song","summary":"Tom Sawyer",
           "payload":{"name":"Tom Sawyer"},
           "source":{"title":"Example","url":"https://example.com/tom","accessedDate":"2026-12-13"},
           "confidence":"high"}
        ]}
        """;

    private const string ProposalJson = """
        {"items":[
          {"clientRef":"details","kind":"artist_details","summary":"Origin GB, formed 1968",
           "payload":{"originCountryCode":"GB","formedDate":"1968"},
           "source":{"title":"Example","url":"https://example.com/rush","accessedDate":"2026-12-13"},
           "confidence":"high"},
          {"clientRef":"geddy","kind":"person","summary":"Geddy Lee",
           "payload":{"birthName":"Geddy Lee","birthDate":"1953-07-29"},
           "source":{"title":"Example","url":"https://example.com/rush","accessedDate":"2026-12-13"},
           "confidence":"high"},
          {"clientRef":"classic","kind":"line_up","summary":"Classic line-up",
           "payload":{"name":"Classic","startDate":"1974"},
           "source":{"title":"Example","url":"https://example.com/rush","accessedDate":"2026-12-13"},
           "confidence":"medium"},
          {"clientRef":"geddy-member","kind":"line_up_member","summary":"Geddy Lee, lead vocals",
           "payload":{"lineUpRef":"classic","personRef":"geddy","roleNames":["lead vocals"]},
           "source":{"title":"Example","url":"https://example.com/rush","accessedDate":"2026-12-13"},
           "confidence":"high"},
          {"clientRef":"moving","kind":"title","summary":"Moving Pictures (album)",
           "payload":{"name":"Moving Pictures","titleTypeCode":"album","originalReleaseDate":"1981"},
           "source":{"title":"Example","url":"https://example.com/rush","accessedDate":"2026-12-13"},
           "confidence":"high"}
        ]}
        """;

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeLlmClient(params JsonObject[] responses) : IIngestionLlmClient
    {
        private int _index;
        public Task<JsonObject> ChatAsync(
            JsonArray messages, JsonArray tools, CancellationToken cancellationToken) =>
            Task.FromResult(responses[Math.Min(_index++, responses.Length - 1)]);
    }

    private sealed class FakeFetcher : IIngestionWebFetcher
    {
        public Task<string> FetchTextAsync(string url, CancellationToken cancellationToken) =>
            Task.FromResult("source text");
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
            AuditEntry auditEntry, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class FakeAgentStore : IAgentDefinitionStore
    {
        private readonly List<AgentDefinition> _definitions = [];
        private readonly List<AgentDefinitionVersion> _versions = [];
        public Task EnsureSeededAsync(
            IReadOnlyList<AgentSeed> seeds, DateTimeOffset now,
            CancellationToken cancellationToken)
        {
            foreach (var seed in seeds.Where(s => _definitions.All(d => d.Key != s.Key)))
            {
                var definition = AgentDefinition.Create(seed.Key, seed.Name, seed.Target, now);
                _definitions.Add(definition);
                _versions.Add(AgentDefinitionVersion.Create(
                    definition.Id, 1, seed.MarkdownContent, "seed", null, now));
            }
            return Task.CompletedTask;
        }
        public Task<IReadOnlyList<AgentDefinition>> ListAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<AgentDefinition>>(_definitions);
        public Task<AgentDefinition?> FindByKeyAsync(string key, CancellationToken ct) =>
            Task.FromResult(_definitions.FirstOrDefault(d => d.Key == key));
        public Task<AgentDefinitionVersion?> FindVersionAsync(
            Guid id, int version, CancellationToken ct) =>
            Task.FromResult(_versions.FirstOrDefault(
                v => v.AgentDefinitionId == id && v.VersionNumber == version));
        public Task<IReadOnlyList<AgentDefinitionVersion>> ListVersionsAsync(
            Guid id, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<AgentDefinitionVersion>>(
                _versions.Where(v => v.AgentDefinitionId == id).ToList());
        public void AddVersion(AgentDefinitionVersion version) => _versions.Add(version);
    }

    private sealed class FakeIngestionStore : IIngestionStore
    {
        public List<IngestionRun> Runs { get; } = [];
        public List<IngestionRunEvent> Events { get; } = [];
        public List<IngestionProposalItem> Items { get; } = [];
        public List<Artist> Artists { get; } = [];
        public List<Person> Persons { get; } = [];
        public List<Title> Titles { get; } = [];
        public List<Song> Songs { get; } = [];
        public List<LineUp> LineUps { get; } = [];
        public List<LineUpMember> Members { get; } = [];
        public List<LineUpMemberRole> MemberRoles { get; } = [];
        public List<TitleCredit> TitleCredits { get; } = [];
        public List<SongCredit> SongCredits { get; } = [];
        public List<Source> Sources { get; } = [];
        public List<Evidence> EvidenceRows { get; } = [];
        public List<TitleType> TitleTypes { get; } = [];
        public List<Role> Roles { get; } = [];
        public List<(string EntityType, IReadOnlyList<string> SearchTerms)> BatchSearchCalls { get; } = [];

        public Task<IngestionRun?> FindRunAsync(Guid runId, CancellationToken ct) =>
            Task.FromResult(Runs.FirstOrDefault(r => r.Id == runId));
        public void AddRun(IngestionRun run) => Runs.Add(run);
        public void AddEvent(IngestionRunEvent runEvent) => Events.Add(runEvent);
        public void AddItem(IngestionProposalItem item) => Items.Add(item);
        public Task<IReadOnlyList<IngestionRunEvent>> ListEventsAsync(Guid runId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<IngestionRunEvent>>(
                Events.Where(e => e.IngestionRunId == runId).OrderBy(e => e.Sequence).ToList());
        public Task<IReadOnlyList<IngestionProposalItem>> ListItemsAsync(Guid runId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<IngestionProposalItem>>(
                Items.Where(i => i.IngestionRunId == runId).ToList());
        public Task<int> NextEventSequenceAsync(Guid runId, CancellationToken ct) =>
            Task.FromResult(Events.Where(e => e.IngestionRunId == runId)
                .Select(e => e.Sequence).DefaultIfEmpty(0).Max() + 1);
        public Task SaveAsync(CancellationToken ct) => Task.CompletedTask;

        public Task<IReadOnlyList<CatalogMatch>> SearchCatalogAsync(
            string entityType, string searchTerm, CancellationToken ct)
        {
            IEnumerable<CatalogMatch> matches = entityType switch
            {
                "artist" => Artists.Where(a => a.Name.Contains(searchTerm))
                    .Select(a => new CatalogMatch("artist", a.Id, a.Name, "draft")),
                "person" => Persons.Where(p => p.BirthName.Contains(searchTerm))
                    .Select(p => new CatalogMatch("person", p.Id, p.BirthName, "draft")),
                "title" => Titles.Where(t => t.Name.Contains(searchTerm))
                    .Select(t => new CatalogMatch("title", t.Id, t.Name, "draft")),
                "song" => Songs.Where(s => s.Name.Contains(searchTerm))
                    .Select(s => new CatalogMatch("song", s.Id, s.Name, "draft")),
                _ => [],
            };
            return Task.FromResult<IReadOnlyList<CatalogMatch>>(matches.ToList());
        }

        public async Task<IReadOnlyList<CatalogSearchCandidate>> SearchCatalogBatchAsync(
            string entityType, IReadOnlyList<string> searchTerms, CancellationToken ct)
        {
            BatchSearchCalls.Add((entityType, searchTerms.ToArray()));
            var candidates = new List<CatalogSearchCandidate>();
            foreach (var term in searchTerms)
            {
                var matches = await SearchCatalogAsync(entityType, term, ct);
                candidates.AddRange(matches.OrderBy(match => match.Name).Take(20)
                    .Select(match => new CatalogSearchCandidate(term.Trim(), match)));
            }

            return candidates;
        }

        public Task<Artist?> FindArtistAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Artists.FirstOrDefault(a => a.Id == id));
        public Task<Person?> FindPersonAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Persons.FirstOrDefault(p => p.Id == id));
        public Task<Title?> FindTitleAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Titles.FirstOrDefault(t => t.Id == id));
        public Task<Song?> FindSongAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Songs.FirstOrDefault(s => s.Id == id));
        public Task<LineUp?> FindLineUpAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(LineUps.FirstOrDefault(l => l.Id == id));
        public Task<TitleType?> FindTitleTypeByCodeAsync(string code, CancellationToken ct) =>
            Task.FromResult(TitleTypes.FirstOrDefault(t => t.Code == code));
        public Task<Role?> FindRoleAsync(string nameOrSlug, CancellationToken ct) =>
            Task.FromResult(Roles.FirstOrDefault(r =>
                r.NormalizedCanonicalName == NameNormalization.Normalize(nameOrSlug) ||
                r.Slug == Role.Slugify(nameOrSlug)));
        public Task<Source?> FindSourceByUrlAsync(string url, CancellationToken ct) =>
            Task.FromResult(Sources.FirstOrDefault(s => s.Url == url));
        public Task<LineUp?> FindLineUpByArtistAndNameAsync(
            Guid artistId, string name, CancellationToken ct) =>
            Task.FromResult(LineUps.FirstOrDefault(l => l.ArtistId == artistId &&
                NameNormalization.Normalize(l.Name) == NameNormalization.Normalize(name)));
        public Task<LineUpMember?> FindLineUpMemberAsync(
            Guid lineUpId, Guid personId, CancellationToken ct) =>
            Task.FromResult(Members.FirstOrDefault(
                m => m.LineUpId == lineUpId && m.PersonId == personId && !m.IsDeleted));
        public Task<bool> MemberRoleExistsAsync(Guid memberId, Guid roleId, CancellationToken ct) =>
            Task.FromResult(MemberRoles.Any(r => r.LineUpMemberId == memberId && r.RoleId == roleId));
        public Task<bool> TitleCreditExistsAsync(
            Guid titleId, Guid personId, Guid roleId, CancellationToken ct) =>
            Task.FromResult(TitleCredits.Any(c =>
                c.TitleId == titleId && c.PersonId == personId && c.RoleId == roleId));
        public Task<bool> SongCreditExistsAsync(
            Guid songId, Guid personId, Guid roleId, CancellationToken ct) =>
            Task.FromResult(SongCredits.Any(c =>
                c.SongId == songId && c.PersonId == personId && c.RoleId == roleId));

        public void AddArtist(Artist artist) => Artists.Add(artist);
        public void AddPerson(Person person) => Persons.Add(person);
        public void AddTitle(Title title) => Titles.Add(title);
        public void AddSong(Song song) => Songs.Add(song);
        public void AddLineUp(LineUp lineUp) => LineUps.Add(lineUp);
        public void AddLineUpMember(LineUpMember member) => Members.Add(member);
        public void AddLineUpMemberRole(LineUpMemberRole memberRole) => MemberRoles.Add(memberRole);
        public void AddTitleCredit(TitleCredit credit) => TitleCredits.Add(credit);
        public void AddSongCredit(SongCredit credit) => SongCredits.Add(credit);
        public void AddSource(Source source) => Sources.Add(source);
        public void AddEvidence(Evidence evidence) => EvidenceRows.Add(evidence);
    }
}
