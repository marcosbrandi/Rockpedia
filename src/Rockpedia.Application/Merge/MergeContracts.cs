using Rockpedia.Application.Common;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Community;

namespace Rockpedia.Application.Merge;

/// <summary>
/// Record merge (P1-C, owner scope 2026-12-13): an Admin merges a duplicate
/// Artist, Person, Title or Song into a survivor. Preview lists every
/// reference that will be repointed or deduplicated, the conflicts and
/// their deterministic resolution, and any blocker. Execution applies the
/// same plan in one transaction, soft-deletes the loser with
/// <c>merged_into_id</c> set, and the old id redirects to the survivor.
/// Survivor fields are unchanged (no field-level merge in V1) and merging
/// is not automatically reversible.
/// </summary>
public sealed record PreviewMergeCommand(
    ActorContext Actor, string EntityType, Guid SurvivorId, Guid LoserId);

public sealed record ExecuteMergeCommand(
    ActorContext Actor, string EntityType, Guid SurvivorId, Guid LoserId);

public sealed record MergeRelationCount(
    string Relation, int Repointed, int Deduplicated);

public sealed record MergePreviewResult(
    string EntityType,
    Guid SurvivorId,
    string SurvivorName,
    string SurvivorStatus,
    Guid LoserId,
    string LoserName,
    string LoserStatus,
    bool CanMerge,
    IReadOnlyList<MergeRelationCount> Relations,
    IReadOnlyList<string> Conflicts,
    IReadOnlyList<string> Blockers);

public sealed record MergeResult(
    string EntityType,
    Guid SurvivorId,
    string SurvivorName,
    Guid LoserId,
    string LoserName,
    IReadOnlyList<MergeRelationCount> Relations,
    IReadOnlyList<string> Conflicts,
    DateTimeOffset MergedAt);

/// <summary>
/// Every table that can reference a mergeable record, loaded tracked so the
/// planner can repoint and deduplicate in one unit of work. The FK
/// inventory behind this list comes from the EF configurations: Artist is
/// referenced by line-ups, titles, the person link, artist aliases,
/// recording/track artists, comments and images; Person by line-up
/// members, title/song/recording credits, activity periods, default
/// roles, person aliases and images; Title by title songs, title credits,
/// title genres, release titles, tracks, ratings, collection items,
/// comments and images; Song by title songs, song credits, song genres,
/// recordings and comments. Evidence follows deduplicated members,
/// credits and activity periods. Merging is a rare Admin operation, so V1
/// loads the relevant sets whole; the boundary allows filtered loading
/// later without changing the plan logic.
/// </summary>
public sealed class MergeWorkspace
{
    public List<Artist> Artists { get; init; } = [];
    public List<Person> Persons { get; init; } = [];
    public List<Title> Titles { get; init; } = [];
    public List<Song> Songs { get; init; } = [];
    public List<LineUp> LineUps { get; init; } = [];
    public List<LineUpMember> LineUpMembers { get; init; } = [];
    public List<LineUpMemberRole> LineUpMemberRoles { get; init; } = [];
    public List<TitleCredit> TitleCredits { get; init; } = [];
    public List<SongCredit> SongCredits { get; init; } = [];
    public List<RecordingCredit> RecordingCredits { get; init; } = [];
    public List<PersonActivityPeriod> PersonActivityPeriods { get; init; } = [];
    public List<PersonDefaultRole> PersonDefaultRoles { get; init; } = [];
    public List<PersonAlias> PersonAliases { get; init; } = [];
    public List<ArtistAlias> ArtistAliases { get; init; } = [];
    public List<TitleGenre> TitleGenres { get; init; } = [];
    public List<SongGenre> SongGenres { get; init; } = [];
    public List<TitleSong> TitleSongs { get; init; } = [];
    public List<Recording> Recordings { get; init; } = [];
    public List<RecordingArtist> RecordingArtists { get; init; } = [];
    public List<ReleaseTitle> ReleaseTitles { get; init; } = [];
    public List<Track> Tracks { get; init; } = [];
    public List<TrackArtist> TrackArtists { get; init; } = [];
    public List<TitleRating> TitleRatings { get; init; } = [];
    public List<SongRating> SongRatings { get; init; } = [];
    public List<CollectionItem> CollectionItems { get; init; } = [];
    public List<Comment> Comments { get; init; } = [];
    public List<CatalogImage> CatalogImages { get; init; } = [];
    public List<Evidence> Evidence { get; init; } = [];

    /// <summary>Hard-removes a pure association row (P1-A: no soft-delete).</summary>
    public required Action<object> Remove { get; init; }

    /// <summary>Adds a replacement row (release-title alternate-key swap).</summary>
    public required Action<object> Add { get; init; }
}

public interface IMergeStore
{
    Task<MergeWorkspace> LoadWorkspaceAsync(CancellationToken cancellationToken);
}
