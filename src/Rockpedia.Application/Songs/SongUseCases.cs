using System.Text.Json;
using Rockpedia.Application.Common;
using Rockpedia.Application.Genres;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.Songs;

public sealed record SongResult(
    Guid Id, string Name, string? Description, string Status, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? FirstPublishedAt, DateTimeOffset? PublishedAt,
    Guid? MergedIntoId = null)
{
    public static SongResult From(Song song) => new(
        song.Id, song.Name, song.Description,
        song.Status.ToStorageValue(), song.IsDeleted,
        song.CreatedAt, song.UpdatedAt, song.FirstPublishedAt, song.PublishedAt,
        song.MergedIntoId);
}

public sealed record CreateSongCommand(
    ActorContext Actor, string Name, string? Description = null);
public sealed record RenameSongCommand(ActorContext Actor, Guid SongId, string Name);
public sealed record UpdateSongDetailsCommand(
    ActorContext Actor, Guid SongId, string? Description);
public sealed record PublishSongCommand(ActorContext Actor, Guid SongId);
public sealed record ArchiveSongCommand(ActorContext Actor, Guid SongId);
public sealed record RepublishSongCommand(ActorContext Actor, Guid SongId);
public sealed record SoftDeleteSongCommand(ActorContext Actor, Guid SongId);
public sealed record RestoreSongCommand(ActorContext Actor, Guid SongId);
public sealed record GetSongQuery(ActorContext? Actor, Guid SongId);
/// <summary>
/// Song search; genre filtering is the direct SongGenre classification
/// (step 3.3), never the Title-context classification: OR by default,
/// AND when MatchAllGenres is set, parent includes subgenres by default.
/// </summary>
public sealed record SearchSongsQuery(
    ActorContext? Actor, string? SearchTerm, int Page, int PageSize,
    IReadOnlyList<Guid>? GenreIds = null, bool MatchAllGenres = false,
    bool IncludeSubgenres = true);
public sealed record SearchSongsResult(
    IReadOnlyList<SongResult> Items, int Page, int PageSize, int TotalCount);

public interface ISongStore
{
    Task<Song?> FindByIdAsync(Guid songId, bool includeDeleted, CancellationToken cancellationToken);
    void Add(Song song);
    Task<(IReadOnlyList<Song> Items, int TotalCount)> SearchAsync(
        string? searchTerm, bool includeUnpublished, int page, int pageSize,
        CancellationToken cancellationToken,
        IReadOnlyList<IReadOnlyList<Guid>>? genreGroups = null,
        bool matchAllGenres = false);
}

internal static class SongSnapshot
{
    public static string Serialize(Song song) => JsonSerializer.Serialize(new
    {
        id = song.Id, name = song.Name,
        // Q9 redaction: long text is audited by length only.
        descriptionLength = song.Description?.Length,
        status = song.Status.ToStorageValue(),
        isDeleted = song.IsDeleted, createdAt = song.CreatedAt, updatedAt = song.UpdatedAt,
        firstPublishedAt = song.FirstPublishedAt, publishedAt = song.PublishedAt,
    });
}

/// <summary>Song write use cases; Song is the composition, with no Artist of its own.</summary>
public sealed class SongCommandHandlers(
    ISongStore songStore, ICatalogUnitOfWork unitOfWork, TimeProvider timeProvider)
{
    public async Task<UseCaseResult<SongResult>> HandleAsync(
        CreateSongCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<SongResult>.Forbidden("Only an Admin can create catalog records.");
        }

        Song song;
        try
        {
            song = Song.Create(command.Name, timeProvider.GetUtcNow(), command.Description);
        }
        catch (DomainException exception)
        {
            return UseCaseResult<SongResult>.ValidationFailed(exception.Message);
        }

        songStore.Add(song);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(Song), song.Id,
            "create", beforeJson: null, SongSnapshot.Serialize(song),
            () => SongResult.From(song), cancellationToken);
    }

    public Task<UseCaseResult<SongResult>> HandleAsync(
        RenameSongCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.SongId, "rename",
            (song, now) => song.Rename(command.Name, now), cancellationToken);

    public Task<UseCaseResult<SongResult>> HandleAsync(
        UpdateSongDetailsCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.SongId, "update_details",
            (song, now) => song.UpdateDescriptiveFields(command.Description, now),
            cancellationToken);

    public Task<UseCaseResult<SongResult>> HandleAsync(
        PublishSongCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.SongId, "publish",
            (song, now) => song.Publish(now), cancellationToken);

    public Task<UseCaseResult<SongResult>> HandleAsync(
        ArchiveSongCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.SongId, "archive",
            (song, now) => song.Archive(now), cancellationToken);

    public Task<UseCaseResult<SongResult>> HandleAsync(
        RepublishSongCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.SongId, "republish",
            (song, now) => song.Republish(now), cancellationToken);

    public Task<UseCaseResult<SongResult>> HandleAsync(
        SoftDeleteSongCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.SongId, "soft_delete",
            (song, now) => song.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<SongResult>> HandleAsync(
        RestoreSongCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.SongId, "restore",
            (song, now) => song.Restore(now), cancellationToken);

    private async Task<UseCaseResult<SongResult>> ExecuteAsync(
        ActorContext actor, Guid songId, string operation,
        Action<Song, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Song), songId,
                operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<SongResult>.Forbidden("Only an Admin can change catalog records.");
        }

        var song = await songStore.FindByIdAsync(songId, includeDeleted: true, cancellationToken);
        if (song is null)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Song), songId,
                operation, "Song not found.", cancellationToken);
            return UseCaseResult<SongResult>.NotFound("Song not found.");
        }

        var beforeJson = SongSnapshot.Serialize(song);
        try
        {
            mutate(song, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Song), songId,
                operation, exception.Message, cancellationToken);
            return UseCaseResult<SongResult>.ValidationFailed(exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Song), song.Id,
            operation, beforeJson, SongSnapshot.Serialize(song),
            () => SongResult.From(song), cancellationToken);
    }
}

public sealed class SongQueryHandlers(ISongStore songStore, IGenreStore? genreStore = null)
{
    public async Task<UseCaseResult<SongResult>> HandleAsync(
        GetSongQuery query, CancellationToken cancellationToken)
    {
        var song = await songStore.FindByIdAsync(
            query.SongId, includeDeleted: true, cancellationToken);
        if (song is null)
        {
            return UseCaseResult<SongResult>.NotFound("Song not found.");
        }

        if (song.MergedIntoId is not null)
        {
            var redirect = await CatalogUseCaseSupport.ResolveMergeRedirectAsync(
                song,
                candidate => candidate.MergedIntoId,
                id => songStore.FindByIdAsync(id, includeDeleted: true, cancellationToken),
                cancellationToken);
            if (redirect is null || redirect.Value.Survivor.IsDeleted ||
                (query.Actor?.IsAdmin != true &&
                 redirect.Value.Survivor.Status != CatalogStatus.Published))
            {
                return UseCaseResult<SongResult>.NotFound("Song not found.");
            }

            return UseCaseResult<SongResult>.Success(
                SongResult.From(song) with
                {
                    MergedIntoId = redirect.Value.SurvivorId,
                });
        }

        if (song.IsDeleted ||
            (query.Actor?.IsAdmin != true && song.Status != CatalogStatus.Published))
        {
            return UseCaseResult<SongResult>.NotFound("Song not found.");
        }

        return UseCaseResult<SongResult>.Success(SongResult.From(song));
    }

    public async Task<UseCaseResult<SearchSongsResult>> HandleAsync(
        SearchSongsQuery query, CancellationToken cancellationToken)
    {
        if (!CatalogUseCaseSupport.IsValidPage(query.Page, query.PageSize))
        {
            return UseCaseResult<SearchSongsResult>.ValidationFailed(
                "Page must be at least 1 and page size between 1 and 100.");
        }

        var genreGroups = await GenreFilterExpansion.ExpandAsync(
            genreStore, query.GenreIds, query.IncludeSubgenres, cancellationToken);
        var (items, totalCount) = await songStore.SearchAsync(
            string.IsNullOrWhiteSpace(query.SearchTerm) ? null : query.SearchTerm.Trim(),
            includeUnpublished: query.Actor?.IsAdmin == true,
            query.Page, query.PageSize, cancellationToken,
            genreGroups, query.MatchAllGenres);
        return UseCaseResult<SearchSongsResult>.Success(new SearchSongsResult(
            items.Select(SongResult.From).ToList(), query.Page, query.PageSize, totalCount));
    }
}
