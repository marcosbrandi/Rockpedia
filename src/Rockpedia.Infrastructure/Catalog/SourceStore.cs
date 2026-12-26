using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Sources;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

public sealed class SourceStore(CatalogDbContext dbContext) : ISourceStore
{
    public Task<Source?> FindSourceByIdAsync(
        Guid sourceId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.Sources.FirstOrDefaultAsync(
            source => source.Id == sourceId && (includeDeleted || !source.IsDeleted),
            cancellationToken);

    public void AddSource(Source source) => dbContext.Sources.Add(source);

    public async Task<IReadOnlyList<Source>> ListSourcesAsync(
        bool includeInactive, string? search, CancellationToken cancellationToken,
        bool includeDeleted = false)
    {
        var query = dbContext.Sources.AsNoTracking();
        if (!includeDeleted) query = query.Where(source => !source.IsDeleted);
        if (!includeInactive)
        {
            query = query.Where(source => source.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(source =>
                source.Title.ToLower().Contains(term) ||
                (source.AuthorOrPublisher != null &&
                 source.AuthorOrPublisher.ToLower().Contains(term)));
        }

        return await query
            .OrderBy(source => source.Title)
            .ThenBy(source => source.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Evidence?> FindEvidenceByIdAsync(
        Guid evidenceId, bool includeDeleted, CancellationToken cancellationToken) =>
        dbContext.Evidence.FirstOrDefaultAsync(
            evidence => evidence.Id == evidenceId &&
                        (includeDeleted || !evidence.IsDeleted),
            cancellationToken);

    public void AddEvidence(Evidence evidence) => dbContext.Evidence.Add(evidence);

    public async Task<IReadOnlyList<EvidenceRow>> ListEvidenceByTargetAsync(
        EvidenceTargetType targetType, Guid targetId,
        bool includeInactiveSources, CancellationToken cancellationToken,
        bool includeDeleted = false)
    {
        var query = dbContext.Evidence.AsNoTracking();
        if (!includeDeleted) query = query.Where(evidence => !evidence.IsDeleted);
        query = targetType switch
        {
            EvidenceTargetType.LineUpMember =>
                query.Where(evidence => evidence.LineUpMemberId == targetId),
            EvidenceTargetType.TitleCredit =>
                query.Where(evidence => evidence.TitleCreditId == targetId),
            EvidenceTargetType.SongCredit =>
                query.Where(evidence => evidence.SongCreditId == targetId),
            EvidenceTargetType.RecordingCredit =>
                query.Where(evidence => evidence.RecordingCreditId == targetId),
            EvidenceTargetType.PersonActivityPeriod =>
                query.Where(evidence => evidence.PersonActivityPeriodId == targetId),
            _ => throw new DomainException(
                $"Unknown evidence target type '{targetType}'."),
        };

        return await JoinSourcesAsync(query, includeInactiveSources, cancellationToken,
            includeDeletedSources: includeDeleted);
    }

    public async Task<IReadOnlyList<EvidenceRow>> ListEvidenceBySourceAsync(
        Guid sourceId, bool includeUnpublishedTargets,
        CancellationToken cancellationToken, bool includeDeleted = false)
    {
        var evidenceQuery = dbContext.Evidence.AsNoTracking()
            .Where(evidence => evidence.SourceId == sourceId);
        if (!includeDeleted) evidenceQuery = evidenceQuery.Where(evidence => !evidence.IsDeleted);
        var rows = await JoinSourcesAsync(
            evidenceQuery, includeInactiveSources: true, cancellationToken,
            includeDeletedSources: includeDeleted);
        if (includeUnpublishedTargets)
        {
            return rows;
        }

        var visibleTargets = new HashSet<(EvidenceTargetType Type, Guid Id)>();
        foreach (var group in rows.GroupBy(row => row.Evidence.TargetType))
        {
            var ids = group.Select(row => row.Evidence.TargetId).Distinct().ToArray();
            var visibleIds = await VisibleTargetIds(group.Key, isAdmin: false)
                .Where(id => ids.Contains(id))
                .ToListAsync(cancellationToken);
            foreach (var id in visibleIds)
                visibleTargets.Add((group.Key, id));
        }

        return rows.Where(row => visibleTargets.Contains(
            (row.Evidence.TargetType, row.Evidence.TargetId))).ToList();
    }

    public Task<bool> TargetIsVisibleAsync(
        EvidenceTargetType targetType, Guid targetId, bool isAdmin,
        CancellationToken cancellationToken) =>
        VisibleTargetIds(targetType, isAdmin).AnyAsync(id => id == targetId, cancellationToken);

    private IQueryable<Guid> VisibleTargetIds(EvidenceTargetType targetType, bool isAdmin) =>
        targetType switch
        {
            EvidenceTargetType.LineUpMember =>
                from member in dbContext.LineUpMembers.AsNoTracking()
                join lineUp in dbContext.LineUps.AsNoTracking()
                    on member.LineUpId equals lineUp.Id
                join artist in dbContext.Artists.AsNoTracking()
                    on lineUp.ArtistId equals artist.Id
                where !member.IsDeleted && !lineUp.IsDeleted && !artist.IsDeleted &&
                      (isAdmin || (lineUp.Status == CatalogStatus.Published &&
                                   artist.Status == CatalogStatus.Published))
                select member.Id,
            EvidenceTargetType.TitleCredit =>
                from credit in dbContext.TitleCredits.AsNoTracking()
                join title in dbContext.Titles.AsNoTracking()
                    on credit.TitleId equals title.Id
                where !credit.IsDeleted && !title.IsDeleted &&
                      (isAdmin || title.Status == CatalogStatus.Published)
                select credit.Id,
            EvidenceTargetType.SongCredit =>
                from credit in dbContext.SongCredits.AsNoTracking()
                join song in dbContext.Songs.AsNoTracking()
                    on credit.SongId equals song.Id
                where !credit.IsDeleted && !song.IsDeleted &&
                      (isAdmin || song.Status == CatalogStatus.Published)
                select credit.Id,
            EvidenceTargetType.RecordingCredit =>
                from credit in dbContext.RecordingCredits.AsNoTracking()
                join recording in dbContext.Recordings.AsNoTracking()
                    on credit.RecordingId equals recording.Id
                where !credit.IsDeleted && !recording.IsDeleted &&
                      (isAdmin || recording.Status == CatalogStatus.Published)
                select credit.Id,
            EvidenceTargetType.PersonActivityPeriod =>
                from period in dbContext.PersonActivityPeriods.AsNoTracking()
                join person in dbContext.Persons.AsNoTracking()
                    on period.PersonId equals person.Id
                where !period.IsDeleted && !person.IsDeleted &&
                      (isAdmin || person.Status == CatalogStatus.Published)
                select period.Id,
            _ => throw new DomainException(
                $"Unknown evidence target type '{targetType}'."),
        };

    private async Task<IReadOnlyList<EvidenceRow>> JoinSourcesAsync(
        IQueryable<Evidence> query, bool includeInactiveSources,
        CancellationToken cancellationToken, bool includeDeletedSources = false)
    {
        var rows = await (
            from evidence in query
            join source in dbContext.Sources.AsNoTracking()
                on evidence.SourceId equals source.Id
            where (includeDeletedSources || !source.IsDeleted) &&
                  (includeInactiveSources || source.IsActive)
            orderby source.Title, evidence.CreatedAt, evidence.Id
            select new EvidenceRow(evidence, source))
            .ToListAsync(cancellationToken);
        return rows;
    }
}
