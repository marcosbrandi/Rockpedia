using Rockpedia.Application.Common;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Community;

namespace Rockpedia.Application.Dashboard;

/// <summary>
/// Dashboard aggregation (step 3.4, owner-approved 2026-12-12). Every
/// indicator is computed over Published, non-deleted records only
/// (P2-18), so Draft/Archived existence cannot be inferred from totals.
/// Live refresh is layered on top without changing these queries: a
/// successful catalog commit signals IDashboardChangeNotifier and the
/// dashboard client refetches this same aggregation.
/// </summary>
public sealed record GetDashboardQuery(
    IReadOnlyList<Guid>? GenreIds = null,
    bool MatchAllGenres = false,
    bool IncludeSubgenres = true,
    Guid? TitleTypeId = null,
    Guid? ArtistId = null,
    int? Decade = null,
    int? YearFrom = null,
    int? YearTo = null,
    int? MinVotes = null,
    string? Search = null,
    int Limit = 10);

public sealed record DashboardTotalsResult(
    int Artists, int People, int Titles, int Songs, int Releases,
    int Recordings);

public sealed record TitlesByTypeResult(
    Guid TitleTypeId, string Code, string Name, int Count);

public sealed record CommunityTotalsResult(
    int Ratings, int VisibleComments, int Collectors);

public sealed record RatingDistributionResult(decimal Score, int Count);

public sealed record DashboardRankedResult(
    Guid Id, string Name, Guid? ArtistId, string? ArtistName,
    decimal AverageScore, int VoteCount);

public sealed record MostCollectedResult(
    Guid TitleId, string TitleName, Guid ArtistId, string ArtistName,
    int CollectorCount);

public sealed record MostCommentedResult(
    string TargetType, Guid TargetId, string Name, int CommentCount);

public sealed record LatestAdditionResult(
    Guid TitleId, string TitleName, Guid ArtistId, string ArtistName,
    DateTimeOffset? PublishedAt);

public sealed record TitlesByDecadeResult(int Decade, int Count);

public sealed record TopGenreResult(
    Guid GenreId, string Name, string Slug, Guid? ParentGenreId, int TitleCount);

public sealed record DashboardResult(
    DashboardTotalsResult Totals,
    IReadOnlyList<TitlesByTypeResult> TitlesByType,
    CommunityTotalsResult Community,
    IReadOnlyList<RatingDistributionResult> RatingDistribution,
    IReadOnlyList<DashboardRankedResult> TopTitles,
    IReadOnlyList<DashboardRankedResult> TopArtists,
    IReadOnlyList<DashboardRankedResult> TopSongs,
    IReadOnlyList<MostCollectedResult> MostCollected,
    IReadOnlyList<MostCommentedResult> MostCommented,
    IReadOnlyList<LatestAdditionResult> LatestAdditions,
    IReadOnlyList<TitlesByDecadeResult> TitlesByDecade,
    int TitlesWithUnknownYear,
    IReadOnlyList<TopGenreResult> TopGenres,
    int EffectiveMinVotes);

/// <summary>Raw rows the dashboard aggregates over. The store loads live
/// rows; the handler applies Published visibility and every rule, which
/// keeps the aggregation unit-testable with a fake store.</summary>
public sealed record DashboardSnapshot(
    IReadOnlyList<Artist> Artists,
    IReadOnlyList<Person> People,
    IReadOnlyList<Title> Titles,
    IReadOnlyList<TitleType> TitleTypes,
    IReadOnlyList<Song> Songs,
    IReadOnlyList<Release> Releases,
    IReadOnlyList<Recording> Recordings,
    IReadOnlyList<TitleRating> Ratings,
    IReadOnlyList<CollectionItem> CollectionItems,
    IReadOnlyList<Comment> Comments,
    IReadOnlyList<TitleSong> TitleSongs,
    IReadOnlyList<TitleGenre> TitleGenres,
    IReadOnlyList<SongGenre> SongGenres,
    IReadOnlyList<Genre> Genres,
    int RegisteredUsers);

public interface IDashboardStore
{
    Task<DashboardSnapshot> LoadAsync(CancellationToken cancellationToken);
}

public sealed class DashboardQueryHandlers(IDashboardStore store)
{
    /// <summary>Privacy minimum for most-collected (step 3.4).</summary>
    public const int MostCollectedMinimumCollectors = 5;

    public async Task<UseCaseResult<DashboardResult>> HandleAsync(
        GetDashboardQuery query, CancellationToken cancellationToken)
    {
        var snapshot = await store.LoadAsync(cancellationToken);
        return UseCaseResult<DashboardResult>.Success(Aggregate(snapshot, query));
    }

    internal static DashboardResult Aggregate(
        DashboardSnapshot snapshot, GetDashboardQuery query)
    {
        var limit = Math.Clamp(query.Limit, 1, 25);
        var artists = Published(snapshot.Artists);
        var people = Published(snapshot.People);
        var titles = Published(snapshot.Titles);
        var songs = Published(snapshot.Songs);
        var releases = Published(snapshot.Releases);
        var recordings = Published(snapshot.Recordings);
        var artistById = artists.ToDictionary(a => a.Id);
        var titleById = titles.ToDictionary(t => t.Id);
        var songById = songs.ToDictionary(s => s.Id);
        var typeById = snapshot.TitleTypes
            .Where(t => !t.IsDeleted).ToDictionary(t => t.Id);
        var genres = snapshot.Genres.Where(g => !g.IsDeleted && g.IsActive).ToList();
        var genreById = genres.ToDictionary(g => g.Id);

        bool IsRatingEligible(Title title) =>
            typeById.TryGetValue(title.TitleTypeId, out var type) &&
            type.IsActive && type.IsRatingEligible;

        var ratings = snapshot.Ratings
            .Where(r => !r.IsDeleted && titleById.TryGetValue(r.TitleId, out var t) &&
                        IsRatingEligible(t))
            .ToList();
        var ratingsByTitle = ratings.GroupBy(r => r.TitleId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var visibleComments = snapshot.Comments
            .Where(c => !c.IsDeleted &&
                        c.ModerationState == CommentModerationState.Visible &&
                        c.TargetType switch
                        {
                            CommentTargetType.Title => titleById.ContainsKey(c.TargetId),
                            CommentTargetType.Artist => artistById.ContainsKey(c.TargetId),
                            _ => songById.ContainsKey(c.TargetId),
                        })
            .ToList();

        var collectionItems = snapshot.CollectionItems
            .Where(i => !i.IsDeleted && titleById.ContainsKey(i.TitleId))
            .ToList();

        var effectiveMinVotes = query.MinVotes is { } requested
            ? Math.Max(1, requested)
            : MinimumVotesTier(snapshot.RegisteredUsers, ratings.Count);

        // Genre filter expansion: selected genres plus their subgenres
        // when include-subgenres is on (step 3.3 default).
        var selectedGenreIds = (query.GenreIds ?? [])
            .Where(genreById.ContainsKey).Distinct().ToList();
        HashSet<Guid> Expand(Guid genreId)
        {
            var set = new HashSet<Guid> { genreId };
            if (query.IncludeSubgenres)
            {
                foreach (var child in genres.Where(g => g.ParentGenreId == genreId))
                {
                    set.Add(child.Id);
                }
            }

            return set;
        }

        var titleGenreIds = snapshot.TitleGenres
            .Where(g => !g.IsDeleted && titleById.ContainsKey(g.TitleId) &&
                        genreById.ContainsKey(g.GenreId))
            .GroupBy(g => g.TitleId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.GenreId).ToHashSet());
        var songGenreIds = snapshot.SongGenres
            .Where(g => !g.IsDeleted && songById.ContainsKey(g.SongId) &&
                        genreById.ContainsKey(g.GenreId))
            .GroupBy(g => g.SongId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.GenreId).ToHashSet());

        bool GenreMatches(HashSet<Guid>? assigned)
        {
            if (selectedGenreIds.Count == 0)
            {
                return true;
            }

            if (assigned is null || assigned.Count == 0)
            {
                return false;
            }

            return query.MatchAllGenres
                ? selectedGenreIds.All(id => Expand(id).Overlaps(assigned))
                : selectedGenreIds.Any(id => Expand(id).Overlaps(assigned));
        }

        bool YearMatches(int? year)
        {
            if (query.Decade is { } decade &&
                (year is null || year.Value / 10 * 10 != decade))
            {
                return false;
            }

            if (query.YearFrom is { } from && (year is null || year < from))
            {
                return false;
            }

            if (query.YearTo is { } to && (year is null || year > to))
            {
                return false;
            }

            return true;
        }

        bool SearchMatches(string name) =>
            string.IsNullOrWhiteSpace(query.Search) ||
            name.Contains(query.Search.Trim(), StringComparison.OrdinalIgnoreCase);

        bool TitleMatches(Title title, bool applySearch = true) =>
            (query.TitleTypeId is null || title.TitleTypeId == query.TitleTypeId) &&
            (query.ArtistId is null || title.ArtistId == query.ArtistId) &&
            YearMatches(title.OriginalReleaseDate?.Year) &&
            GenreMatches(titleGenreIds.GetValueOrDefault(title.Id)) &&
            (!applySearch || SearchMatches(title.Name));

        var filteredTitles = titles
            .Where(t => IsRatingEligible(t) && TitleMatches(t))
            .ToList();

        DashboardRankedResult Ranked(
            Guid id, string name, Guid? artistId, List<TitleRating> votes) =>
            new(id, name, artistId,
                artistId is { } aid && artistById.TryGetValue(aid, out var artist)
                    ? artist.Name
                    : null,
                votes.Average(v => v.Score), votes.Count);

        static IOrderedEnumerable<DashboardRankedResult> OrderRanked(
            IEnumerable<DashboardRankedResult> rows) =>
            rows.OrderByDescending(r => r.AverageScore)
                .ThenByDescending(r => r.VoteCount)
                .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(r => r.Id);

        var topTitles = OrderRanked(filteredTitles
                .Where(t => ratingsByTitle.TryGetValue(t.Id, out var votes) &&
                            votes.Count >= effectiveMinVotes)
                .Select(t => Ranked(t.Id, t.Name, t.ArtistId, ratingsByTitle[t.Id])))
            .Take(limit).ToList();

        // Artist metric is pooled from eligible Title ratings; there is
        // no ArtistRating (step 3.4). Search applies to the Artist name,
        // the other dimensions to the pooled Titles.
        var topArtists = OrderRanked(filteredTitles
                .Where(t => artistById.ContainsKey(t.ArtistId))
                .GroupBy(t => t.ArtistId)
                .Select(group => new
                {
                    Artist = artistById[group.Key],
                    Votes = group
                        .SelectMany(t => ratingsByTitle.GetValueOrDefault(t.Id) ?? [])
                        .ToList(),
                })
                .Where(x => x.Votes.Count >= effectiveMinVotes &&
                            SearchMatches(x.Artist.Name))
                .Select(x => Ranked(x.Artist.Id, x.Artist.Name, null, x.Votes)))
            .Take(limit).ToList();

        // Ratings are canonical by Title (owner decision 2026-12-12), so
        // the Song metric pools the ratings of Published, rating-eligible
        // Titles containing the Song via TitleSong. A Title rating counts
        // once per containing Title. The genre dimension applies to the
        // direct SongGenre classification; TitleType/Artist/decade apply
        // through the containing Titles.
        var titleSongs = snapshot.TitleSongs
            .Where(ts => !ts.IsDeleted && titleById.ContainsKey(ts.TitleId) &&
                         songById.ContainsKey(ts.SongId))
            .ToList();
        var containingTitlesBySong = titleSongs
            .GroupBy(ts => ts.SongId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(ts => titleById[ts.TitleId])
                    .Where(t => IsRatingEligible(t) &&
                                (query.TitleTypeId is null ||
                                 t.TitleTypeId == query.TitleTypeId) &&
                                (query.ArtistId is null ||
                                 t.ArtistId == query.ArtistId) &&
                                YearMatches(t.OriginalReleaseDate?.Year))
                    .DistinctBy(t => t.Id)
                    .ToList());
        var topSongs = OrderRanked(songs
                .Where(s => SearchMatches(s.Name) &&
                            GenreMatches(songGenreIds.GetValueOrDefault(s.Id)))
                .Select(s => new
                {
                    Song = s,
                    Votes = (containingTitlesBySong.GetValueOrDefault(s.Id) ?? [])
                        .SelectMany(t => ratingsByTitle.GetValueOrDefault(t.Id) ?? [])
                        .ToList(),
                })
                .Where(x => x.Votes.Count >= effectiveMinVotes)
                .Select(x => Ranked(x.Song.Id, x.Song.Name, null, x.Votes)))
            .Take(limit).ToList();

        var mostCollected = collectionItems
            .GroupBy(i => i.TitleId)
            .Select(g => new
            {
                Title = titleById[g.Key],
                Collectors = g.Select(i => i.UserId).Distinct().Count(),
            })
            .Where(x => x.Collectors >= MostCollectedMinimumCollectors)
            .OrderByDescending(x => x.Collectors)
            .ThenBy(x => x.Title.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Title.Id)
            .Take(limit)
            .Select(x => new MostCollectedResult(
                x.Title.Id, x.Title.Name, x.Title.ArtistId,
                artistById.GetValueOrDefault(x.Title.ArtistId)?.Name ?? string.Empty,
                x.Collectors))
            .ToList();

        string CommentTargetName(Comment comment) => comment.TargetType switch
        {
            CommentTargetType.Title => titleById[comment.TargetId].Name,
            CommentTargetType.Artist => artistById[comment.TargetId].Name,
            _ => songById[comment.TargetId].Name,
        };

        var mostCommented = visibleComments
            .GroupBy(c => (c.TargetType, c.TargetId))
            .Select(g => new MostCommentedResult(
                g.Key.TargetType.ToStorageValue(), g.Key.TargetId,
                CommentTargetName(g.First()), g.Count()))
            .OrderByDescending(x => x.CommentCount)
            .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.TargetId)
            .Take(limit)
            .ToList();

        var latestAdditions = titles
            .OrderByDescending(t => t.FirstPublishedAt ?? t.PublishedAt ?? t.CreatedAt)
            .ThenBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(t => t.Id)
            .Take(limit)
            .Select(t => new LatestAdditionResult(
                t.Id, t.Name, t.ArtistId,
                artistById.GetValueOrDefault(t.ArtistId)?.Name ?? string.Empty,
                t.FirstPublishedAt ?? t.PublishedAt))
            .ToList();

        var titlesByDecade = titles
            .Where(t => t.OriginalReleaseDate is not null)
            .GroupBy(t => t.OriginalReleaseDate!.Year / 10 * 10)
            .OrderBy(g => g.Key)
            .Select(g => new TitlesByDecadeResult(g.Key, g.Count()))
            .ToList();

        var topGenres = genres
            .Select(genre =>
            {
                var ids = Expand(genre.Id);
                var count = titleGenreIds
                    .Where(pair => pair.Value.Overlaps(ids))
                    .Select(pair => pair.Key)
                    .Distinct()
                    .Count();
                return new TopGenreResult(
                    genre.Id, genre.CanonicalName, genre.Slug,
                    genre.ParentGenreId, count);
            })
            .Where(g => g.TitleCount > 0)
            .OrderByDescending(g => g.TitleCount)
            .ThenBy(g => g.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(g => g.GenreId)
            .Take(limit)
            .ToList();

        var distribution = Enumerable.Range(0, 21)
            .Select(i => i * 0.5m)
            .Select(score => new RatingDistributionResult(
                score, ratings.Count(r => r.Score == score)))
            .ToList();

        return new DashboardResult(
            new DashboardTotalsResult(
                artists.Count, people.Count, titles.Count, songs.Count,
                releases.Count, recordings.Count),
            titles.GroupBy(t => t.TitleTypeId)
                .Where(g => typeById.ContainsKey(g.Key))
                .Select(g => new TitlesByTypeResult(
                    g.Key, typeById[g.Key].Code, typeById[g.Key].Name, g.Count()))
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .ToList(),
            new CommunityTotalsResult(
                ratings.Count,
                visibleComments.Count,
                collectionItems.Select(i => i.UserId).Distinct().Count()),
            distribution,
            topTitles,
            topArtists,
            topSongs,
            mostCollected,
            mostCommented,
            latestAdditions,
            titlesByDecade,
            titles.Count(t => t.OriginalReleaseDate is null),
            topGenres,
            effectiveMinVotes);
    }

    /// <summary>Approved minimum-vote tiers (2026-12-06): both community
    /// thresholds must be met and the highest qualifying tier applies.
    /// Used when the caller does not pass an explicit minimum.</summary>
    internal static int MinimumVotesTier(int registeredUsers, int globalVotes) =>
        (registeredUsers, globalVotes) switch
        {
            (>= 1000, >= 5000) => 10,
            (>= 500, >= 1500) => 5,
            (>= 200, >= 500) => 3,
            (>= 50, >= 100) => 2,
            _ => 1,
        };

    private static List<T> Published<T>(IReadOnlyList<T> rows)
        where T : CatalogEntity =>
        rows.Where(r => !r.IsDeleted && r.Status == CatalogStatus.Published)
            .ToList();
}
