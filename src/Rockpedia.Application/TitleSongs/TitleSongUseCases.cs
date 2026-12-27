using System.Text.Json;
using Rockpedia.Application.Common;
using Rockpedia.Application.Songs;
using Rockpedia.Application.Titles;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.TitleSongs;

public sealed record TitleSongResult(
    Guid Id, Guid TitleId, Guid SongId, int DefaultPosition, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, string? SongName = null)
{
    public static TitleSongResult From(TitleSong titleSong) => new(
        titleSong.Id, titleSong.TitleId, titleSong.SongId, titleSong.DefaultPosition,
        titleSong.IsDeleted, titleSong.CreatedAt, titleSong.UpdatedAt);
}

public sealed record AddTitleSongCommand(
    ActorContext Actor, Guid TitleId, Guid SongId, int DefaultPosition);
public sealed record ChangeTitleSongPositionCommand(
    ActorContext Actor, Guid TitleSongId, int DefaultPosition);
public sealed record SoftDeleteTitleSongCommand(ActorContext Actor, Guid TitleSongId);
public sealed record RestoreTitleSongCommand(ActorContext Actor, Guid TitleSongId);
public sealed record ListTitleSongsQuery(ActorContext? Actor, Guid TitleId);

public interface ITitleSongStore
{
    Task<TitleSong?> FindByIdAsync(
        Guid titleSongId, bool includeDeleted, CancellationToken cancellationToken);
    void Add(TitleSong titleSong);
    Task<IReadOnlyList<TitleSongResult>> ListByTitleAsync(
        Guid titleId, bool includeUnpublishedSongs, CancellationToken cancellationToken);
}

internal static class TitleSongSnapshot
{
    public static string Serialize(TitleSong titleSong) => JsonSerializer.Serialize(new
    {
        id = titleSong.Id, titleId = titleSong.TitleId, songId = titleSong.SongId,
        defaultPosition = titleSong.DefaultPosition, isDeleted = titleSong.IsDeleted,
        createdAt = titleSong.CreatedAt, updatedAt = titleSong.UpdatedAt,
    });
}

/// <summary>
/// Title–Song association use cases. No lifecycle of its own (slice-2
/// answer 5); (Title, Song) and (Title, position) uniqueness conflicts
/// surface as typed conflicts.
/// </summary>
public sealed class TitleSongCommandHandlers(
    ITitleSongStore titleSongStore,
    ITitleStore titleStore,
    ISongStore songStore,
    ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<UseCaseResult<TitleSongResult>> HandleAsync(
        AddTitleSongCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<TitleSongResult>.Forbidden(
                "Only an Admin can change catalog records.");
        }

        var title = await titleStore.FindByIdAsync(
            command.TitleId, includeDeleted: false, cancellationToken);
        if (title is null)
        {
            return UseCaseResult<TitleSongResult>.NotFound("Title not found.");
        }

        var song = await songStore.FindByIdAsync(
            command.SongId, includeDeleted: false, cancellationToken);
        if (song is null)
        {
            return UseCaseResult<TitleSongResult>.NotFound("Song not found.");
        }

        TitleSong titleSong;
        try
        {
            titleSong = TitleSong.Create(
                command.TitleId, command.SongId, command.DefaultPosition,
                timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<TitleSongResult>.ValidationFailed(exception.Message);
        }

        titleSongStore.Add(titleSong);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(TitleSong),
            titleSong.Id, "create", beforeJson: null, TitleSongSnapshot.Serialize(titleSong),
            () => TitleSongResult.From(titleSong), cancellationToken);
    }

    public Task<UseCaseResult<TitleSongResult>> HandleAsync(
        ChangeTitleSongPositionCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.TitleSongId, "change_position",
            (titleSong, now) => titleSong.ChangeDefaultPosition(command.DefaultPosition, now),
            cancellationToken);

    public Task<UseCaseResult<TitleSongResult>> HandleAsync(
        SoftDeleteTitleSongCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.TitleSongId, "soft_delete",
            (titleSong, now) => titleSong.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<TitleSongResult>> HandleAsync(
        RestoreTitleSongCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.TitleSongId, "restore",
            (titleSong, now) => titleSong.Restore(now), cancellationToken);

    private async Task<UseCaseResult<TitleSongResult>> ExecuteAsync(
        ActorContext actor, Guid titleSongId, string operation,
        Action<TitleSong, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(TitleSong), titleSongId,
                operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<TitleSongResult>.Forbidden(
                "Only an Admin can change catalog records.");
        }

        var titleSong = await titleSongStore.FindByIdAsync(
            titleSongId, includeDeleted: true, cancellationToken);
        if (titleSong is null)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(TitleSong), titleSongId,
                operation, "Title song not found.", cancellationToken);
            return UseCaseResult<TitleSongResult>.NotFound("Title song not found.");
        }

        var beforeJson = TitleSongSnapshot.Serialize(titleSong);
        try
        {
            mutate(titleSong, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(TitleSong), titleSongId,
                operation, exception.Message, cancellationToken);
            return UseCaseResult<TitleSongResult>.ValidationFailed(exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(TitleSong), titleSong.Id,
            operation, beforeJson, TitleSongSnapshot.Serialize(titleSong),
            () => TitleSongResult.From(titleSong), cancellationToken);
    }
}

public sealed class TitleSongQueryHandlers(
    ITitleSongStore titleSongStore, ITitleStore titleStore)
{
    /// <summary>
    /// Ordered track listing of a Title. The public only sees it when the
    /// Title itself is Published (P2-14).
    /// </summary>
    public async Task<UseCaseResult<IReadOnlyList<TitleSongResult>>> HandleAsync(
        ListTitleSongsQuery query, CancellationToken cancellationToken)
    {
        var title = await titleStore.FindByIdAsync(
            query.TitleId, includeDeleted: false, cancellationToken);
        if (title is null ||
            (query.Actor?.IsAdmin != true && title.Status != CatalogStatus.Published))
        {
            return UseCaseResult<IReadOnlyList<TitleSongResult>>.NotFound("Title not found.");
        }

        var items = await titleSongStore.ListByTitleAsync(
            query.TitleId, includeUnpublishedSongs: query.Actor?.IsAdmin == true,
            cancellationToken);
        return UseCaseResult<IReadOnlyList<TitleSongResult>>.Success(items);
    }
}
