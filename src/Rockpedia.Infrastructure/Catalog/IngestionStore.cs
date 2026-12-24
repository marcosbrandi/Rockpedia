using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Ingestion;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Ingestion;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

public sealed class IngestionStore(CatalogDbContext dbContext) : IIngestionStore
{
    public Task<IngestionRun?> FindRunAsync(Guid runId, CancellationToken cancellationToken) =>
        dbContext.IngestionRuns.FirstOrDefaultAsync(run => run.Id == runId, cancellationToken);

    public void AddRun(IngestionRun run) => dbContext.IngestionRuns.Add(run);
    public void AddEvent(IngestionRunEvent runEvent) => dbContext.IngestionRunEvents.Add(runEvent);
    public void AddItem(IngestionProposalItem item) => dbContext.IngestionProposalItems.Add(item);

    public async Task<IReadOnlyList<IngestionRunEvent>> ListEventsAsync(
        Guid runId, CancellationToken cancellationToken) =>
        await dbContext.IngestionRunEvents.AsNoTracking()
            .Where(e => e.IngestionRunId == runId).OrderBy(e => e.Sequence)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<IngestionProposalItem>> ListItemsAsync(
        Guid runId, CancellationToken cancellationToken) =>
        await dbContext.IngestionProposalItems
            .Where(item => item.IngestionRunId == runId)
            .OrderBy(item => item.CreatedAt).ThenBy(item => item.ClientRef)
            .ToListAsync(cancellationToken);

    public async Task<int> NextEventSequenceAsync(Guid runId, CancellationToken cancellationToken)
    {
        var persisted = await dbContext.IngestionRunEvents
            .Where(e => e.IngestionRunId == runId)
            .Select(e => (int?)e.Sequence).MaxAsync(cancellationToken) ?? 0;
        var pending = dbContext.ChangeTracker.Entries<IngestionRunEvent>()
            .Where(entry => entry.Entity.IngestionRunId == runId)
            .Select(entry => entry.Entity.Sequence).DefaultIfEmpty(0).Max();
        return Math.Max(persisted, pending) + 1;
    }

    public Task SaveAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);

    public async Task<IReadOnlyList<CatalogMatch>> SearchCatalogAsync(
        string entityType, string searchTerm, CancellationToken cancellationToken)
    {
        var term = searchTerm.Trim();
        if (term.Length == 0) return [];
        // Contains search on the display name; exact duplicate marking is
        // done by normalized comparison in the Application layer.
        return entityType.Trim().ToLowerInvariant() switch
        {
            "artist" => (await dbContext.Artists.AsNoTracking()
                    .Where(a => !a.IsDeleted && a.Name.Contains(term))
                    .OrderBy(a => a.Name).Take(20).ToListAsync(cancellationToken))
                .Select(a => new CatalogMatch("artist", a.Id, a.Name, a.Status.ToStorageValue()))
                .ToList(),
            "person" => (await dbContext.Persons.AsNoTracking()
                    .Where(p => !p.IsDeleted && p.BirthName.Contains(term))
                    .OrderBy(p => p.BirthName).Take(20).ToListAsync(cancellationToken))
                .Select(p => new CatalogMatch("person", p.Id, p.BirthName, p.Status.ToStorageValue()))
                .ToList(),
            "title" => (await dbContext.Titles.AsNoTracking()
                    .Where(t => !t.IsDeleted && t.Name.Contains(term))
                    .OrderBy(t => t.Name).Take(20).ToListAsync(cancellationToken))
                .Select(t => new CatalogMatch("title", t.Id, t.Name, t.Status.ToStorageValue()))
                .ToList(),
            "song" => (await dbContext.Songs.AsNoTracking()
                    .Where(s => !s.IsDeleted && s.Name.Contains(term))
                    .OrderBy(s => s.Name).Take(20).ToListAsync(cancellationToken))
                .Select(s => new CatalogMatch("song", s.Id, s.Name, s.Status.ToStorageValue()))
                .ToList(),
            _ => throw new DomainException(
                $"Unknown catalog entity type '{entityType}'. Use artist, person, title or song."),
        };
    }

    public async Task<IReadOnlyList<CatalogSearchCandidate>> SearchCatalogBatchAsync(
        string entityType, IReadOnlyList<string> searchTerms, CancellationToken cancellationToken)
    {
        var terms = searchTerms.Select(term => term.Trim())
            .Where(term => term.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (terms.Length == 0) return [];

        return entityType.Trim().ToLowerInvariant() switch
        {
            "person" => await SearchPersonsAsync(terms, cancellationToken),
            "title" => await SearchTitlesAsync(terms, cancellationToken),
            "song" => await SearchSongsAsync(terms, cancellationToken),
            _ => throw new DomainException(
                $"Unknown batch-search entity type '{entityType}'. Use person, title or song."),
        };
    }

    private async Task<IReadOnlyList<CatalogSearchCandidate>> SearchPersonsAsync(
        IReadOnlyList<string> terms, CancellationToken cancellationToken)
    {
        var firstTerm = terms[0];
        var query = dbContext.Persons.AsNoTracking()
            .Where(person => !person.IsDeleted && person.BirthName.Contains(firstTerm))
            .OrderBy(person => person.BirthName).Take(20)
            .Select(person => new
            {
                SearchTerm = firstTerm,
                person.Id,
                Name = person.BirthName,
                person.Status
            });
        foreach (var term in terms.Skip(1))
        {
            var termQuery = dbContext.Persons.AsNoTracking()
                .Where(person => !person.IsDeleted && person.BirthName.Contains(term))
                .OrderBy(person => person.BirthName).Take(20)
                .Select(person => new
                {
                    SearchTerm = term,
                    person.Id,
                    Name = person.BirthName,
                    person.Status
                });
            query = query.Concat(termQuery);
        }

        var rows = await query.OrderBy(row => row.SearchTerm).ThenBy(row => row.Name)
            .ToListAsync(cancellationToken);
        return rows.Select(row => new CatalogSearchCandidate(
            row.SearchTerm,
            new CatalogMatch("person", row.Id, row.Name, row.Status.ToStorageValue())))
            .ToList();
    }

    private async Task<IReadOnlyList<CatalogSearchCandidate>> SearchTitlesAsync(
        IReadOnlyList<string> terms, CancellationToken cancellationToken)
    {
        var firstTerm = terms[0];
        var query = dbContext.Titles.AsNoTracking()
            .Where(title => !title.IsDeleted && title.Name.Contains(firstTerm))
            .OrderBy(title => title.Name).Take(20)
            .Select(title => new
            {
                SearchTerm = firstTerm,
                title.Id,
                title.Name,
                title.Status
            });
        foreach (var term in terms.Skip(1))
        {
            var termQuery = dbContext.Titles.AsNoTracking()
                .Where(title => !title.IsDeleted && title.Name.Contains(term))
                .OrderBy(title => title.Name).Take(20)
                .Select(title => new
                {
                    SearchTerm = term,
                    title.Id,
                    title.Name,
                    title.Status
                });
            query = query.Concat(termQuery);
        }

        var rows = await query.OrderBy(row => row.SearchTerm).ThenBy(row => row.Name)
            .ToListAsync(cancellationToken);
        return rows.Select(row => new CatalogSearchCandidate(
            row.SearchTerm,
            new CatalogMatch("title", row.Id, row.Name, row.Status.ToStorageValue())))
            .ToList();
    }

    private async Task<IReadOnlyList<CatalogSearchCandidate>> SearchSongsAsync(
        IReadOnlyList<string> terms, CancellationToken cancellationToken)
    {
        var firstTerm = terms[0];
        var query = dbContext.Songs.AsNoTracking()
            .Where(song => !song.IsDeleted && song.Name.Contains(firstTerm))
            .OrderBy(song => song.Name).Take(20)
            .Select(song => new
            {
                SearchTerm = firstTerm,
                song.Id,
                song.Name,
                song.Status
            });
        foreach (var term in terms.Skip(1))
        {
            var termQuery = dbContext.Songs.AsNoTracking()
                .Where(song => !song.IsDeleted && song.Name.Contains(term))
                .OrderBy(song => song.Name).Take(20)
                .Select(song => new
                {
                    SearchTerm = term,
                    song.Id,
                    song.Name,
                    song.Status
                });
            query = query.Concat(termQuery);
        }

        var rows = await query.OrderBy(row => row.SearchTerm).ThenBy(row => row.Name)
            .ToListAsync(cancellationToken);
        return rows.Select(row => new CatalogSearchCandidate(
            row.SearchTerm,
            new CatalogMatch("song", row.Id, row.Name, row.Status.ToStorageValue())))
            .ToList();
    }

    public Task<Artist?> FindArtistAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Artists.FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted, cancellationToken);
    public Task<Person?> FindPersonAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Persons.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted, cancellationToken);
    public Task<Title?> FindTitleAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Titles.FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted, cancellationToken);
    public Task<Song?> FindSongAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Songs.FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted, cancellationToken);
    public Task<LineUp?> FindLineUpAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.LineUps.FirstOrDefaultAsync(l => l.Id == id && !l.IsDeleted, cancellationToken);

    public Task<TitleType?> FindTitleTypeByCodeAsync(string code, CancellationToken cancellationToken) =>
        dbContext.TitleTypes.FirstOrDefaultAsync(
            t => t.Code == code.Trim().ToLowerInvariant() && !t.IsDeleted, cancellationToken);

    public async Task<Role?> FindRoleAsync(string nameOrSlug, CancellationToken cancellationToken)
    {
        var normalized = NameNormalization.Normalize(nameOrSlug);
        var slug = Role.Slugify(nameOrSlug.Trim());
        return await dbContext.Roles.FirstOrDefaultAsync(
            r => !r.IsDeleted &&
                 (r.NormalizedCanonicalName == normalized || r.Slug == slug),
            cancellationToken);
    }

    public Task<Source?> FindSourceByUrlAsync(string url, CancellationToken cancellationToken) =>
        dbContext.Sources.FirstOrDefaultAsync(
            s => s.Url == url.Trim() && !s.IsDeleted, cancellationToken);

    public async Task<LineUp?> FindLineUpByArtistAndNameAsync(
        Guid artistId, string name, CancellationToken cancellationToken)
    {
        var candidates = await dbContext.LineUps
            .Where(l => l.ArtistId == artistId && !l.IsDeleted)
            .ToListAsync(cancellationToken);
        var normalized = NameNormalization.Normalize(name);
        return candidates.FirstOrDefault(
            l => NameNormalization.Normalize(l.Name) == normalized);
    }

    public Task<LineUpMember?> FindLineUpMemberAsync(
        Guid lineUpId, Guid personId, CancellationToken cancellationToken) =>
        dbContext.LineUpMembers.FirstOrDefaultAsync(
            m => m.LineUpId == lineUpId && m.PersonId == personId && !m.IsDeleted,
            cancellationToken);

    public Task<bool> MemberRoleExistsAsync(Guid memberId, Guid roleId, CancellationToken cancellationToken) =>
        dbContext.LineUpMemberRoles.AnyAsync(
            r => r.LineUpMemberId == memberId && r.RoleId == roleId && !r.IsDeleted,
            cancellationToken);
    public Task<bool> TitleCreditExistsAsync(Guid titleId, Guid personId, Guid roleId, CancellationToken cancellationToken) =>
        dbContext.TitleCredits.AnyAsync(
            c => c.TitleId == titleId && c.PersonId == personId && c.RoleId == roleId && !c.IsDeleted,
            cancellationToken);
    public Task<bool> SongCreditExistsAsync(Guid songId, Guid personId, Guid roleId, CancellationToken cancellationToken) =>
        dbContext.SongCredits.AnyAsync(
            c => c.SongId == songId && c.PersonId == personId && c.RoleId == roleId && !c.IsDeleted,
            cancellationToken);

    public void AddArtist(Artist artist) => dbContext.Artists.Add(artist);
    public void AddPerson(Person person) => dbContext.Persons.Add(person);
    public void AddTitle(Title title) => dbContext.Titles.Add(title);
    public void AddSong(Song song) => dbContext.Songs.Add(song);
    public void AddLineUp(LineUp lineUp) => dbContext.LineUps.Add(lineUp);
    public void AddLineUpMember(LineUpMember member) => dbContext.LineUpMembers.Add(member);
    public void AddLineUpMemberRole(LineUpMemberRole memberRole) =>
        dbContext.LineUpMemberRoles.Add(memberRole);
    public void AddTitleCredit(TitleCredit credit) => dbContext.TitleCredits.Add(credit);
    public void AddSongCredit(SongCredit credit) => dbContext.SongCredits.Add(credit);
    public void AddSource(Source source) => dbContext.Sources.Add(source);
    public void AddEvidence(Evidence evidence) => dbContext.Evidence.Add(evidence);
}
