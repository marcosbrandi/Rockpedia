using System.Text.Json;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Community;

namespace Rockpedia.Application.Dashboard;

public sealed record RankingThresholdTierInput(
    int Order, int MinimumRegisteredUsers, int MinimumGlobalVotes, int MinimumItemVotes);

public sealed record RankingThresholdTierResult(
    Guid Id, int Order, int MinimumRegisteredUsers, int MinimumGlobalVotes,
    int MinimumItemVotes, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static RankingThresholdTierResult From(RankingThresholdTier tier) => new(
        tier.Id, tier.Order, tier.MinimumRegisteredUsers, tier.MinimumGlobalVotes,
        tier.MinimumItemVotes, tier.CreatedAt, tier.UpdatedAt);
}

public sealed record GetRankingSettingsQuery(ActorContext Actor);
public sealed record SaveRankingSettingsCommand(
    ActorContext Actor, IReadOnlyList<RankingThresholdTierInput> Tiers);
public sealed record PreviewRankingSettingsQuery(
    ActorContext Actor, IReadOnlyList<RankingThresholdTierInput> Tiers);

public sealed record RankingChangeResult(
    Guid Id, string Name, string Change,
    int? CurrentPosition, int? ProposedPosition,
    decimal? CurrentAverageScore, decimal? ProposedAverageScore);

public sealed record RankingExcludedItemResult(Guid Id, string Name, int VoteCount);

public sealed record RankingPreviewSectionResult(
    string RankingName,
    IReadOnlyList<DashboardRankedResult> Current,
    IReadOnlyList<DashboardRankedResult> Proposed,
    IReadOnlyList<RankingChangeResult> Changes,
    IReadOnlyList<RankingExcludedItemResult> CurrentExcluded,
    IReadOnlyList<RankingExcludedItemResult> ProposedExcluded)
{
    public int CurrentExcludedForInsufficientVotes => CurrentExcluded.Count;
    public int ProposedExcludedForInsufficientVotes => ProposedExcluded.Count;
}

public sealed record RankingSettingsPreviewResult(
    int CurrentMinimumVotes, int ProposedMinimumVotes,
    RankingPreviewSectionResult Titles,
    RankingPreviewSectionResult Artists,
    RankingPreviewSectionResult Songs);

public interface IRankingThresholdTierStore
{
    Task<IReadOnlyList<RankingThresholdTier>> ListAsync(CancellationToken cancellationToken);
}

public sealed class RankingSettingsHandlers(
    IRankingThresholdTierStore settingsStore,
    IDashboardStore dashboardStore,
    ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<UseCaseResult<IReadOnlyList<RankingThresholdTierResult>>> HandleAsync(
        GetRankingSettingsQuery query, CancellationToken cancellationToken)
    {
        if (!query.Actor.IsAdmin)
            return UseCaseResult<IReadOnlyList<RankingThresholdTierResult>>.Forbidden("Only an Admin can view ranking settings.");
        var tiers = await settingsStore.ListAsync(cancellationToken);
        return UseCaseResult<IReadOnlyList<RankingThresholdTierResult>>.Success(
            tiers.OrderBy(t => t.Order).Select(RankingThresholdTierResult.From).ToList());
    }

    public async Task<UseCaseResult<IReadOnlyList<RankingThresholdTierResult>>> HandleAsync(
        SaveRankingSettingsCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
            return UseCaseResult<IReadOnlyList<RankingThresholdTierResult>>.Forbidden("Only an Admin can change ranking settings.");
        var validation = Validate(command.Tiers);
        if (validation is not null)
            return UseCaseResult<IReadOnlyList<RankingThresholdTierResult>>.ValidationFailed(validation);

        var existing = (await settingsStore.ListAsync(cancellationToken)).OrderBy(t => t.Order).ToList();
        if (existing.Count != 5)
            return UseCaseResult<IReadOnlyList<RankingThresholdTierResult>>.Conflict("The five default ranking tiers have not been initialized.");

        var orderedInputs = command.Tiers.OrderBy(t => t.Order).ToList();
        var beforeJson = JsonSerializer.Serialize(existing.Select(ToInput));
        var now = timeProvider.GetUtcNow();
        for (var i = 0; i < existing.Count; i++)
        {
            var tier = orderedInputs[i];
            try
            {
                existing[i].Update(tier.Order, tier.MinimumRegisteredUsers,
                    tier.MinimumGlobalVotes, tier.MinimumItemVotes, now);
            }
            catch (DomainException exception)
            {
                return UseCaseResult<IReadOnlyList<RankingThresholdTierResult>>.ValidationFailed(exception.Message);
            }
        }

        var afterJson = JsonSerializer.Serialize(existing.Select(ToInput));
        var committed = await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, "RankingSettings", existing[0].Id,
            "update", beforeJson, afterJson,
            () => (IReadOnlyList<RankingThresholdTierResult>)existing
                .OrderBy(t => t.Order).Select(RankingThresholdTierResult.From).ToList(),
            cancellationToken);
        return committed;
    }

    public async Task<UseCaseResult<RankingSettingsPreviewResult>> HandleAsync(
        PreviewRankingSettingsQuery query, CancellationToken cancellationToken)
    {
        if (!query.Actor.IsAdmin)
            return UseCaseResult<RankingSettingsPreviewResult>.Forbidden("Only an Admin can preview ranking settings.");
        var validation = Validate(query.Tiers);
        if (validation is not null)
            return UseCaseResult<RankingSettingsPreviewResult>.ValidationFailed(validation);

        var snapshot = await dashboardStore.LoadAsync(cancellationToken);
        var currentTiers = snapshot.RankingThresholdTiers ?? [];
        if (currentTiers.Count != 5)
            return UseCaseResult<RankingSettingsPreviewResult>.Conflict("The five default ranking tiers have not been initialized.");

        var now = timeProvider.GetUtcNow();
        var orderedInputs = query.Tiers.OrderBy(t => t.Order).ToList();
        var orderedCurrent = currentTiers.OrderBy(t => t.Order).ToList();
        var proposedTiers = orderedInputs.Select((input, index) =>
            RankingThresholdTier.Create(input.Order, input.MinimumRegisteredUsers,
                input.MinimumGlobalVotes, input.MinimumItemVotes, now,
                orderedCurrent[index].Id)).ToList();

        var currentDashboard = DashboardQueryHandlers.Aggregate(
            snapshot, new GetDashboardQuery(Limit: 10));
        var proposedSnapshot = snapshot with { RankingThresholdTiers = proposedTiers };
        var proposedDashboard = DashboardQueryHandlers.Aggregate(
            proposedSnapshot, new GetDashboardQuery(Limit: 10));

        var currentExcluded = CountExcluded(snapshot, currentDashboard.EffectiveMinVotes);
        var proposedExcluded = CountExcluded(snapshot, proposedDashboard.EffectiveMinVotes);

        return UseCaseResult<RankingSettingsPreviewResult>.Success(
            new RankingSettingsPreviewResult(
                currentDashboard.EffectiveMinVotes,
                proposedDashboard.EffectiveMinVotes,
                BuildSection("Titles", currentDashboard.TopTitles, proposedDashboard.TopTitles,
                    currentExcluded.Titles, proposedExcluded.Titles),
                BuildSection("Artists", currentDashboard.TopArtists, proposedDashboard.TopArtists,
                    currentExcluded.Artists, proposedExcluded.Artists),
                BuildSection("Songs", currentDashboard.TopSongs, proposedDashboard.TopSongs,
                    currentExcluded.Songs, proposedExcluded.Songs)));
    }

    private static string? Validate(IReadOnlyList<RankingThresholdTierInput> tiers)
    {
        if (tiers.Count != 5) return "Exactly five ranking tiers are required.";
        var ordered = tiers.OrderBy(t => t.Order).ToList();
        if (ordered.Where((tier, index) => tier.Order != index + 1).Any())
            return "Tier order must be exactly 1 through 5.";
        if (ordered[0].MinimumRegisteredUsers != 0 || ordered[0].MinimumGlobalVotes != 0)
            return "Tier 1 must start at zero registered users and zero global votes.";
        for (var i = 0; i < ordered.Count; i++)
        {
            var tier = ordered[i];
            if (tier.MinimumRegisteredUsers < 0 || tier.MinimumGlobalVotes < 0 ||
                tier.MinimumItemVotes is < 1 or > 10)
                return "Thresholds must be non-negative and minimum item votes must be between 1 and 10.";
            if (i > 0 &&
                (tier.MinimumRegisteredUsers <= ordered[i - 1].MinimumRegisteredUsers ||
                 tier.MinimumGlobalVotes <= ordered[i - 1].MinimumGlobalVotes ||
                 tier.MinimumItemVotes <= ordered[i - 1].MinimumItemVotes))
                return "Each tier must strictly increase registered users, global votes and minimum item votes.";
        }
        return null;
    }

    private static RankingThresholdTierInput ToInput(RankingThresholdTier tier) =>
        new(tier.Order, tier.MinimumRegisteredUsers, tier.MinimumGlobalVotes, tier.MinimumItemVotes);

    private static RankingPreviewSectionResult BuildSection(
        string name, IReadOnlyList<DashboardRankedResult> current,
        IReadOnlyList<DashboardRankedResult> proposed,
        IReadOnlyList<RankingExcludedItemResult> currentExcluded,
        IReadOnlyList<RankingExcludedItemResult> proposedExcluded)
    {
        var currentMap = current.Select((item, index) => (item, position: index + 1))
            .ToDictionary(x => x.item.Id);
        var proposedMap = proposed.Select((item, index) => (item, position: index + 1))
            .ToDictionary(x => x.item.Id);
        var changes = currentMap.Keys.Union(proposedMap.Keys)
            .Select(id =>
            {
                currentMap.TryGetValue(id, out var oldRow);
                proposedMap.TryGetValue(id, out var newRow);
                if (oldRow.item is null)
                    return new RankingChangeResult(id, newRow.item.Name, "entered", null,
                        newRow.position, null, newRow.item.AverageScore);
                if (newRow.item is null)
                    return new RankingChangeResult(id, oldRow.item.Name, "exited",
                        oldRow.position, null, oldRow.item.AverageScore, null);
                if (oldRow.position == newRow.position) return null;
                return new RankingChangeResult(id, newRow.item.Name, "moved",
                    oldRow.position, newRow.position, oldRow.item.AverageScore,
                    newRow.item.AverageScore);
            })
            .Where(change => change is not null)
            .Cast<RankingChangeResult>()
            .OrderBy(change => change.ProposedPosition ?? int.MaxValue)
            .ThenBy(change => change.CurrentPosition ?? int.MaxValue)
            .ToList();
        return new RankingPreviewSectionResult(name, current, proposed, changes,
            currentExcluded, proposedExcluded);
    }

    private static (
        IReadOnlyList<RankingExcludedItemResult> Titles,
        IReadOnlyList<RankingExcludedItemResult> Artists,
        IReadOnlyList<RankingExcludedItemResult> Songs) CountExcluded(
        DashboardSnapshot snapshot, int minVotes)
    {
        var publishedTitles = snapshot.Titles
            .Where(title => !title.IsDeleted && title.Status == CatalogStatus.Published)
            .ToDictionary(title => title.Id);
        var eligibleTypeIds = snapshot.TitleTypes
            .Where(type => !type.IsDeleted && type.IsActive && type.IsRatingEligible)
            .Select(type => type.Id).ToHashSet();
        var eligibleTitles = publishedTitles.Values
            .Where(title => eligibleTypeIds.Contains(title.TitleTypeId)).ToList();
        var titleVotes = snapshot.Ratings
            .Where(rating => !rating.IsDeleted && publishedTitles.ContainsKey(rating.TitleId) &&
                eligibleTypeIds.Contains(publishedTitles[rating.TitleId].TitleTypeId))
            .ToList();
        var byTitle = titleVotes.GroupBy(rating => rating.TitleId)
            .ToDictionary(group => group.Key, group => group.Count());
        var titles = eligibleTitles
            .Select(title => new RankingExcludedItemResult(
                title.Id, title.Name, byTitle.GetValueOrDefault(title.Id)))
            .Where(item => item.VoteCount < minVotes)
            .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var publishedArtists = snapshot.Artists
            .Where(artist => !artist.IsDeleted && artist.Status == CatalogStatus.Published)
            .ToDictionary(artist => artist.Id);
        var artists = eligibleTitles.Where(title => publishedArtists.ContainsKey(title.ArtistId))
            .GroupBy(title => title.ArtistId)
            .Select(group => new RankingExcludedItemResult(
                group.Key, publishedArtists[group.Key].Name,
                group.Sum(title => byTitle.GetValueOrDefault(title.Id))))
            .Where(item => item.VoteCount < minVotes)
            .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var publishedSongs = snapshot.Songs
            .Where(song => !song.IsDeleted && song.Status == CatalogStatus.Published)
            .ToDictionary(song => song.Id);
        var eligibleTitleIds = eligibleTitles.Select(title => title.Id).ToHashSet();
        var eligibleSongIds = snapshot.TitleSongs
            .Where(link => !link.IsDeleted && eligibleTitleIds.Contains(link.TitleId) &&
                           publishedSongs.ContainsKey(link.SongId))
            .Select(link => link.SongId).ToHashSet();
        var bySong = snapshot.SongRatings
            .Where(rating => !rating.IsDeleted && eligibleSongIds.Contains(rating.SongId))
            .GroupBy(rating => rating.SongId)
            .ToDictionary(group => group.Key, group => group.Count());
        var songs = eligibleSongIds.Select(songId => new RankingExcludedItemResult(
                songId, publishedSongs[songId].Name, bySong.GetValueOrDefault(songId)))
            .Where(item => item.VoteCount < minVotes)
            .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return (titles, artists, songs);
    }

}
