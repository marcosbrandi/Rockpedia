using Rockpedia.Application.Artists;
using Rockpedia.Application.Common;
using Rockpedia.Application.Persons;
using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Catalog;

namespace Rockpedia.Application.Tests.Persons;

public sealed class PersonSoloArtistTests
{
    private static readonly ActorContext Admin = ActorContext.Admin("admin-1", Guid.CreateVersion7());
    private readonly PersonStore _persons = new();
    private readonly ArtistStore _artists = new();
    private readonly UnitOfWork _work = new();

    private PersonCommandHandlers Handler => new(_persons, _artists, _work, TimeProvider.System);

    [Fact]
    public async Task CreateSolo_CreatesLinkedDraftsWithBothAuditEntries()
    {
        var result = await Handler.HandleAsync(
            new CreatePersonCommand(Admin, "Ian Gillan", SoloArtistName: "Ian Gillan"),
            CancellationToken.None);
        Assert.True(result.IsSuccess);
        var person = Assert.Single(_persons.Items);
        var artist = Assert.Single(_artists.Items);
        Assert.Equal(artist.Id, person.ArtistId);
        Assert.Equal(artist.Id, result.Value!.ArtistId);
        Assert.Equal("draft", result.Value.Status);
        Assert.Equal(2, _work.Entries.Count);
        Assert.Equal(nameof(Artist), _work.Entries[0].EntityType);
        Assert.Equal(nameof(Person), _work.Entries[1].EntityType);
        Assert.True(_work.Batch);
    }

    [Fact]
    public async Task Create_WithExistingAndNewArtist_IsRejectedBeforeWrites()
    {
        var result = await Handler.HandleAsync(
            new CreatePersonCommand(Admin, "Person", Guid.CreateVersion7(), SoloArtistName: "Stage"),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, result.Status);
        Assert.Empty(_persons.Items);
        Assert.Empty(_artists.Items);
        Assert.Empty(_work.Entries);
    }

    [Fact]
    public async Task Create_WithBlankSoloName_IsRejectedBeforeWrites()
    {
        var result = await Handler.HandleAsync(
            new CreatePersonCommand(Admin, "Person", SoloArtistName: "  "), CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, result.Status);
        Assert.Empty(_persons.Items);
        Assert.Empty(_artists.Items);
    }

    [Fact]
    public async Task Create_AsVisitor_IsForbidden()
    {
        var result = await Handler.HandleAsync(
            new CreatePersonCommand(ActorContext.Visitor(Guid.CreateVersion7()), "Person",
                SoloArtistName: "Stage"), CancellationToken.None);
        Assert.Equal(UseCaseStatus.Forbidden, result.Status);
        Assert.Empty(_persons.Items);
        Assert.Empty(_artists.Items);
    }

    [Fact]
    public async Task Create_WithoutSoloArtist_PreservesExistingFlow()
    {
        var result = await Handler.HandleAsync(new CreatePersonCommand(Admin, "Person"),
            CancellationToken.None);
        Assert.True(result.IsSuccess);
        Assert.Null(result.Value!.ArtistId);
        Assert.Empty(_artists.Items);
        Assert.Single(_work.Entries);
        Assert.False(_work.Batch);
    }

    private sealed class PersonStore : IPersonStore
    {
        public List<Person> Items { get; } = [];
        public void Add(Person person) => Items.Add(person);
        public Task<Person?> FindByIdAsync(Guid id, bool includeDeleted, CancellationToken ct) =>
            Task.FromResult(Items.FirstOrDefault(p => p.Id == id && (includeDeleted || !p.IsDeleted)));
        public Task<Person?> FindLiveByArtistIdAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Items.FirstOrDefault(p => p.ArtistId == id && !p.IsDeleted));
        public Task<(IReadOnlyList<Person> Items, int TotalCount)> SearchAsync(
            string? term, bool unpublished, int page, int size, CancellationToken ct) =>
            Task.FromResult<(IReadOnlyList<Person>, int)>((Items, Items.Count));
        public Task<IReadOnlyList<Person>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Person>>(Items.Where(p => ids.Contains(p.Id)).ToList());
    }

    private sealed class ArtistStore : IArtistStore
    {
        public List<Artist> Items { get; } = [];
        public void Add(Artist artist) => Items.Add(artist);
        public Task<Artist?> FindByIdAsync(Guid id, bool includeDeleted, CancellationToken ct) =>
            Task.FromResult(Items.FirstOrDefault(a => a.Id == id && (includeDeleted || !a.IsDeleted)));
        public Task<(IReadOnlyList<Artist> Items, int TotalCount)> SearchAsync(
            string? term, bool unpublished, int page, int size, CancellationToken ct) =>
            Task.FromResult<(IReadOnlyList<Artist>, int)>((Items, Items.Count));
    }

    private sealed class UnitOfWork : ICatalogUnitOfWork
    {
        public List<AuditEntry> Entries { get; } = [];
        public bool Batch { get; private set; }
        public Task CommitAsync(AuditEntry entry, CancellationToken ct)
        {
            Entries.Add(entry);
            return Task.CompletedTask;
        }
        public Task CommitAsync(IReadOnlyList<AuditEntry> entries, CancellationToken ct)
        {
            Batch = true;
            Entries.AddRange(entries);
            return Task.CompletedTask;
        }
        public Task RecordFailedAttemptAsync(AuditEntry entry, CancellationToken ct) => Task.CompletedTask;
    }
}
