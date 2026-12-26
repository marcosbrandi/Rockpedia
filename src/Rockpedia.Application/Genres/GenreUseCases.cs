using System.Text.Json;
using Rockpedia.Application.Common;
using Rockpedia.Application.Songs;
using Rockpedia.Application.Titles;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.Genres;

public sealed record GenreResult(
    Guid Id, string CanonicalName, string Slug, Guid? ParentGenreId,
    string? Description, int DisplayOrder, bool IsActive, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static GenreResult From(Genre genre) => new(
        genre.Id, genre.CanonicalName, genre.Slug, genre.ParentGenreId,
        genre.Description, genre.DisplayOrder, genre.IsActive, genre.IsDeleted,
        genre.CreatedAt, genre.UpdatedAt);
}

public sealed record GenreAliasResult(
    Guid Id, Guid GenreId, string Alias, string AliasType, string? Note,
    bool IsAmbiguous, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record TitleGenreResult(
    Guid Id, Guid TitleId, Guid GenreId, string GenreName, string GenreSlug,
    bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record SongGenreResult(
    Guid Id, Guid SongId, Guid GenreId, string GenreName, string GenreSlug,
    bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record CreateGenreCommand(
    ActorContext Actor, string CanonicalName, Guid? ParentGenreId,
    string? Description, int DisplayOrder);
public sealed record RenameGenreCommand(ActorContext Actor, Guid GenreId, string CanonicalName);
public sealed record UpdateGenreDetailsCommand(
    ActorContext Actor, Guid GenreId, string? Description, int DisplayOrder);
public sealed record SetGenreParentCommand(
    ActorContext Actor, Guid GenreId, Guid? ParentGenreId);
public sealed record ActivateGenreCommand(ActorContext Actor, Guid GenreId);
public sealed record DeactivateGenreCommand(ActorContext Actor, Guid GenreId);
public sealed record SoftDeleteGenreCommand(ActorContext Actor, Guid GenreId);
public sealed record RestoreGenreCommand(ActorContext Actor, Guid GenreId);
public sealed record AddGenreAliasCommand(
    ActorContext Actor, Guid GenreId, string Alias, string AliasType,
    string? Note, bool OverrideCanonicalCollision = false);
public sealed record SoftDeleteGenreAliasCommand(ActorContext Actor, Guid GenreAliasId);
public sealed record RestoreGenreAliasCommand(ActorContext Actor, Guid GenreAliasId);
public sealed record AddTitleGenreCommand(ActorContext Actor, Guid TitleId, Guid GenreId);
public sealed record SoftDeleteTitleGenreCommand(ActorContext Actor, Guid TitleGenreId);
public sealed record RestoreTitleGenreCommand(ActorContext Actor, Guid TitleGenreId);
public sealed record AddSongGenreCommand(ActorContext Actor, Guid SongId, Guid GenreId);
public sealed record SoftDeleteSongGenreCommand(ActorContext Actor, Guid SongGenreId);
public sealed record RestoreSongGenreCommand(ActorContext Actor, Guid SongGenreId);
public sealed record ListGenresQuery(ActorContext? Actor, bool IncludeDeleted = false);
public sealed record GetGenreQuery(ActorContext? Actor, Guid GenreId);
public sealed record ListGenreAliasesQuery(ActorContext? Actor, Guid GenreId, bool IncludeDeleted = false);
public sealed record ListTitleGenresQuery(ActorContext? Actor, Guid TitleId);
public sealed record ListSongGenresQuery(ActorContext? Actor, Guid SongId);

public interface IGenreStore
{
    Task<Genre?> FindByIdAsync(
        Guid genreId, bool includeDeleted, CancellationToken cancellationToken);
    void Add(Genre genre);
    Task<IReadOnlyList<Genre>> ListAsync(
        bool includeInactive, CancellationToken cancellationToken, bool includeDeleted = false);
    Task<Genre?> FindLiveByNormalizedNameAsync(
        string normalizedName, CancellationToken cancellationToken);
    Task<Genre?> FindLiveBySlugAsync(string slug, CancellationToken cancellationToken);
    Task<IReadOnlyList<Genre>> ListLiveChildrenAsync(
        Guid parentGenreId, CancellationToken cancellationToken);
    Task<GenreAlias?> FindAliasByIdAsync(
        Guid genreAliasId, bool includeDeleted, CancellationToken cancellationToken);
    void AddAlias(GenreAlias alias);
    Task<IReadOnlyList<GenreAlias>> ListAliasesAsync(
        Guid genreId, CancellationToken cancellationToken, bool includeDeleted = false);

    /// <summary>Live aliases with this normalized form on other Genres (ambiguity).</summary>
    Task<int> CountLiveAliasesWithNormalizedAsync(
        string normalizedAlias, Guid excludeGenreId, CancellationToken cancellationToken);
    Task<IReadOnlySet<string>> ListAmbiguousAliasNamesAsync(
        IReadOnlyCollection<string> normalizedAliases, Guid excludeGenreId,
        CancellationToken cancellationToken);

    Task<TitleGenre?> FindTitleGenreByIdAsync(
        Guid titleGenreId, bool includeDeleted, CancellationToken cancellationToken);
    Task<TitleGenre?> FindTitleGenreAsync(
        Guid titleId, Guid genreId, bool includeDeleted,
        CancellationToken cancellationToken);
    void AddTitleGenre(TitleGenre titleGenre);
    Task<IReadOnlyList<TitleGenre>> ListTitleGenresAsync(
        Guid titleId, CancellationToken cancellationToken);
    Task<SongGenre?> FindSongGenreByIdAsync(
        Guid songGenreId, bool includeDeleted, CancellationToken cancellationToken);
    Task<SongGenre?> FindSongGenreAsync(
        Guid songId, Guid genreId, bool includeDeleted,
        CancellationToken cancellationToken);
    void AddSongGenre(SongGenre songGenre);
    Task<IReadOnlyList<SongGenre>> ListSongGenresAsync(
        Guid songId, CancellationToken cancellationToken);
}

/// <summary>
/// Expands selected genre ids into match groups for search filtering
/// (step 3.3): each selected genre forms one group, including its live
/// subgenres by default. OR matches any group; AND requires every group.
/// </summary>
internal static class GenreFilterExpansion
{
    public static async Task<IReadOnlyList<IReadOnlyList<Guid>>> ExpandAsync(
        IGenreStore? genreStore,
        IReadOnlyList<Guid>? genreIds,
        bool includeSubgenres,
        CancellationToken cancellationToken)
    {
        if (genreIds is null || genreIds.Count == 0)
        {
            return [];
        }

        var selected = genreIds.Distinct().ToList();
        if (!includeSubgenres || genreStore is null)
        {
            return selected.Select(id => (IReadOnlyList<Guid>)[id]).ToList();
        }

        var all = await genreStore.ListAsync(
            includeInactive: true, cancellationToken);
        var childrenByParent = all
            .Where(genre => genre.ParentGenreId is not null)
            .GroupBy(genre => genre.ParentGenreId!.Value)
            .ToDictionary(
                group => group.Key, group => group.Select(genre => genre.Id).ToList());
        return selected
            .Select(id =>
            {
                var group = new List<Guid> { id };
                if (childrenByParent.TryGetValue(id, out var children))
                {
                    group.AddRange(children);
                }

                return (IReadOnlyList<Guid>)group;
            })
            .ToList();
    }
}

internal static class GenreSnapshot
{
    public static string Serialize(Genre genre) => JsonSerializer.Serialize(new
    {
        id = genre.Id, canonicalName = genre.CanonicalName, slug = genre.Slug,
        parentGenreId = genre.ParentGenreId,
        // Q9 redaction: long text is audited by length only.
        descriptionLength = genre.Description?.Length,
        displayOrder = genre.DisplayOrder, isActive = genre.IsActive,
        isDeleted = genre.IsDeleted,
        createdAt = genre.CreatedAt, updatedAt = genre.UpdatedAt,
    });

    public static string Serialize(GenreAlias alias) => JsonSerializer.Serialize(new
    {
        id = alias.Id, genreId = alias.GenreId, alias = alias.Alias,
        aliasType = alias.AliasType, note = alias.Note, isDeleted = alias.IsDeleted,
        createdAt = alias.CreatedAt, updatedAt = alias.UpdatedAt,
    });

    public static string Serialize(TitleGenre titleGenre) => JsonSerializer.Serialize(new
    {
        id = titleGenre.Id, titleId = titleGenre.TitleId, genreId = titleGenre.GenreId,
        isDeleted = titleGenre.IsDeleted,
        createdAt = titleGenre.CreatedAt, updatedAt = titleGenre.UpdatedAt,
    });

    public static string Serialize(SongGenre songGenre) => JsonSerializer.Serialize(new
    {
        id = songGenre.Id, songId = songGenre.SongId, genreId = songGenre.GenreId,
        isDeleted = songGenre.IsDeleted,
        createdAt = songGenre.CreatedAt, updatedAt = songGenre.UpdatedAt,
    });
}

/// <summary>
/// Genre administration (step 3.3): depth-two taxonomy, deactivate instead
/// of delete as the primary retirement path, Q7-style alias rules, and
/// independent Title/Song tagging.
/// </summary>
public sealed class GenreCommandHandlers(
    IGenreStore genreStore,
    ITitleStore titleStore,
    ISongStore songStore,
    ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private const string ForbiddenMessage = "Only an Admin can administer catalog genres.";

    public async Task<UseCaseResult<GenreResult>> HandleAsync(
        CreateGenreCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<GenreResult>.Forbidden(ForbiddenMessage);
        }

        var parentError = await ValidateParentAsync(
            command.ParentGenreId, genreId: null, cancellationToken);
        if (parentError is not null)
        {
            return parentError;
        }

        Genre genre;
        try
        {
            genre = Genre.Create(
                command.CanonicalName, command.ParentGenreId, command.Description,
                command.DisplayOrder, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<GenreResult>.ValidationFailed(exception.Message);
        }

        var nameConflict = await genreStore.FindLiveByNormalizedNameAsync(
            genre.NormalizedCanonicalName, cancellationToken);
        var slugConflict = await genreStore.FindLiveBySlugAsync(
            genre.Slug, cancellationToken);
        if (nameConflict is not null || slugConflict is not null)
        {
            return UseCaseResult<GenreResult>.Conflict(
                "A live genre with the same normalized name or slug already exists.");
        }

        genreStore.Add(genre);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(Genre), genre.Id,
            "create", beforeJson: null, GenreSnapshot.Serialize(genre),
            () => GenreResult.From(genre), cancellationToken);
    }

    public Task<UseCaseResult<GenreResult>> HandleAsync(
        RenameGenreCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.GenreId, "rename",
            (genre, now) => genre.Rename(command.CanonicalName, now), cancellationToken);

    public Task<UseCaseResult<GenreResult>> HandleAsync(
        UpdateGenreDetailsCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.GenreId, "update_details",
            (genre, now) => genre.UpdateDetails(
                command.Description, command.DisplayOrder, now),
            cancellationToken);

    public async Task<UseCaseResult<GenreResult>> HandleAsync(
        SetGenreParentCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<GenreResult>.Forbidden(ForbiddenMessage);
        }

        var genre = await genreStore.FindByIdAsync(
            command.GenreId, includeDeleted: false, cancellationToken);
        if (genre is null)
        {
            return UseCaseResult<GenreResult>.NotFound("Genre not found.");
        }

        var parentError = await ValidateParentAsync(
            command.ParentGenreId, command.GenreId, cancellationToken);
        if (parentError is not null)
        {
            return parentError;
        }

        // A genre with live subgenres must stay a root; moving it under a
        // parent would create depth three.
        if (command.ParentGenreId is not null)
        {
            var children = await genreStore.ListLiveChildrenAsync(
                command.GenreId, cancellationToken);
            if (children.Count > 0)
            {
                return UseCaseResult<GenreResult>.ValidationFailed(
                    "A genre with subgenres cannot become a subgenre itself; " +
                    "maximum depth is two.");
            }
        }

        return await ExecuteAsync(command.Actor, command.GenreId, "set_parent",
            (target, now) => target.SetParent(command.ParentGenreId, now),
            cancellationToken);
    }

    public Task<UseCaseResult<GenreResult>> HandleAsync(
        ActivateGenreCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.GenreId, "activate",
            (genre, now) => genre.Activate(now), cancellationToken);

    public Task<UseCaseResult<GenreResult>> HandleAsync(
        DeactivateGenreCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.GenreId, "deactivate",
            (genre, now) => genre.Deactivate(now), cancellationToken);

    public async Task<UseCaseResult<GenreResult>> HandleAsync(
        SoftDeleteGenreCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<GenreResult>.Forbidden(ForbiddenMessage);
        }

        var children = await genreStore.ListLiveChildrenAsync(
            command.GenreId, cancellationToken);
        if (children.Count > 0)
        {
            return UseCaseResult<GenreResult>.Conflict(
                "A genre with live subgenres cannot be soft-deleted; " +
                "deactivate it or reparent its subgenres first.");
        }

        return await ExecuteAsync(command.Actor, command.GenreId, "soft_delete",
            (genre, now) => genre.SoftDelete(now), cancellationToken);
    }

    public Task<UseCaseResult<GenreResult>> HandleAsync(
        RestoreGenreCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.GenreId, "restore",
            (genre, now) => genre.Restore(now), cancellationToken);

    public async Task<UseCaseResult<GenreAliasResult>> HandleAsync(
        AddGenreAliasCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<GenreAliasResult>.Forbidden(ForbiddenMessage);
        }

        var genre = await genreStore.FindByIdAsync(
            command.GenreId, includeDeleted: false, cancellationToken);
        if (genre is null)
        {
            return UseCaseResult<GenreAliasResult>.NotFound("Genre not found.");
        }

        GenreAlias alias;
        try
        {
            alias = GenreAlias.Create(
                command.GenreId, command.Alias,
                GenreAliasTypeExtensions.ParseGenreAliasType(command.AliasType),
                command.Note, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<GenreAliasResult>.ValidationFailed(exception.Message);
        }

        var existingAliases = await genreStore.ListAliasesAsync(
            command.GenreId, cancellationToken);
        if (existingAliases.Any(existing =>
                existing.NormalizedAlias == alias.NormalizedAlias))
        {
            return UseCaseResult<GenreAliasResult>.Conflict(
                "This alias is already registered for the genre.");
        }

        // Q7-style: alias equal to another Genre's canonical name is
        // blocked unless an Admin explicitly overrides with a note.
        var canonicalCollision = await genreStore.FindLiveByNormalizedNameAsync(
            alias.NormalizedAlias, cancellationToken);
        if (canonicalCollision is not null && canonicalCollision.Id != command.GenreId)
        {
            if (!command.OverrideCanonicalCollision ||
                string.IsNullOrWhiteSpace(command.Note))
            {
                return UseCaseResult<GenreAliasResult>.Conflict(
                    "The alias matches another genre's canonical name; " +
                    "an explicit Admin override with a note is required.");
            }
        }

        var ambiguousCount = await genreStore.CountLiveAliasesWithNormalizedAsync(
            alias.NormalizedAlias, command.GenreId, cancellationToken);
        genreStore.AddAlias(alias);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(GenreAlias),
            alias.Id, "create", beforeJson: null, GenreSnapshot.Serialize(alias),
            () => ToResult(alias, ambiguousCount > 0), cancellationToken);
    }

    public Task<UseCaseResult<GenreAliasResult>> HandleAsync(
        SoftDeleteGenreAliasCommand command, CancellationToken cancellationToken) =>
        ExecuteAliasAsync(command.Actor, command.GenreAliasId, "soft_delete",
            (alias, now) => alias.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<GenreAliasResult>> HandleAsync(
        RestoreGenreAliasCommand command, CancellationToken cancellationToken) =>
        ExecuteAliasAsync(command.Actor, command.GenreAliasId, "restore",
            (alias, now) => alias.Restore(now), cancellationToken);

    public async Task<UseCaseResult<TitleGenreResult>> HandleAsync(
        AddTitleGenreCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<TitleGenreResult>.Forbidden(ForbiddenMessage);
        }

        var title = await titleStore.FindByIdAsync(
            command.TitleId, includeDeleted: false, cancellationToken);
        if (title is null)
        {
            return UseCaseResult<TitleGenreResult>.NotFound("Title not found.");
        }

        var genre = await genreStore.FindByIdAsync(
            command.GenreId, includeDeleted: false, cancellationToken);
        if (genre is null)
        {
            return UseCaseResult<TitleGenreResult>.NotFound("Genre not found.");
        }

        if (!genre.IsActive)
        {
            return UseCaseResult<TitleGenreResult>.ValidationFailed(
                "The genre is inactive and cannot be assigned.");
        }

        var existing = await genreStore.FindTitleGenreAsync(
            command.TitleId, command.GenreId, includeDeleted: true, cancellationToken);
        var now = timeProvider.GetUtcNow();
        TitleGenre titleGenre;
        string? beforeJson = null;
        if (existing is not null && !existing.IsDeleted)
        {
            return UseCaseResult<TitleGenreResult>.Conflict(
                "The title already has this genre.");
        }

        if (existing is not null)
        {
            beforeJson = GenreSnapshot.Serialize(existing);
            existing.Restore(now);
            titleGenre = existing;
        }
        else
        {
            titleGenre = TitleGenre.Create(command.TitleId, command.GenreId, now);
            genreStore.AddTitleGenre(titleGenre);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(TitleGenre), titleGenre.Id,
            "create", beforeJson, GenreSnapshot.Serialize(titleGenre),
            () => ToResult(titleGenre, genre), cancellationToken);
    }

    public Task<UseCaseResult<TitleGenreResult>> HandleAsync(
        SoftDeleteTitleGenreCommand command, CancellationToken cancellationToken) =>
        ExecuteTitleGenreAsync(command.Actor, command.TitleGenreId, "soft_delete",
            (titleGenre, now) => titleGenre.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<TitleGenreResult>> HandleAsync(
        RestoreTitleGenreCommand command, CancellationToken cancellationToken) =>
        ExecuteTitleGenreAsync(command.Actor, command.TitleGenreId, "restore",
            (titleGenre, now) => titleGenre.Restore(now), cancellationToken);

    public async Task<UseCaseResult<SongGenreResult>> HandleAsync(
        AddSongGenreCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<SongGenreResult>.Forbidden(ForbiddenMessage);
        }

        var song = await songStore.FindByIdAsync(
            command.SongId, includeDeleted: false, cancellationToken);
        if (song is null)
        {
            return UseCaseResult<SongGenreResult>.NotFound("Song not found.");
        }

        var genre = await genreStore.FindByIdAsync(
            command.GenreId, includeDeleted: false, cancellationToken);
        if (genre is null)
        {
            return UseCaseResult<SongGenreResult>.NotFound("Genre not found.");
        }

        if (!genre.IsActive)
        {
            return UseCaseResult<SongGenreResult>.ValidationFailed(
                "The genre is inactive and cannot be assigned.");
        }

        var existing = await genreStore.FindSongGenreAsync(
            command.SongId, command.GenreId, includeDeleted: true, cancellationToken);
        var now = timeProvider.GetUtcNow();
        SongGenre songGenre;
        string? beforeJson = null;
        if (existing is not null && !existing.IsDeleted)
        {
            return UseCaseResult<SongGenreResult>.Conflict(
                "The song already has this genre.");
        }

        if (existing is not null)
        {
            beforeJson = GenreSnapshot.Serialize(existing);
            existing.Restore(now);
            songGenre = existing;
        }
        else
        {
            songGenre = SongGenre.Create(command.SongId, command.GenreId, now);
            genreStore.AddSongGenre(songGenre);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(SongGenre), songGenre.Id,
            "create", beforeJson, GenreSnapshot.Serialize(songGenre),
            () => ToResult(songGenre, genre), cancellationToken);
    }

    public Task<UseCaseResult<SongGenreResult>> HandleAsync(
        SoftDeleteSongGenreCommand command, CancellationToken cancellationToken) =>
        ExecuteSongGenreAsync(command.Actor, command.SongGenreId, "soft_delete",
            (songGenre, now) => songGenre.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<SongGenreResult>> HandleAsync(
        RestoreSongGenreCommand command, CancellationToken cancellationToken) =>
        ExecuteSongGenreAsync(command.Actor, command.SongGenreId, "restore",
            (songGenre, now) => songGenre.Restore(now), cancellationToken);

    internal static GenreAliasResult ToResult(GenreAlias alias, bool isAmbiguous) => new(
        alias.Id, alias.GenreId, alias.Alias, alias.AliasType, alias.Note,
        isAmbiguous, alias.IsDeleted, alias.CreatedAt, alias.UpdatedAt);

    internal static TitleGenreResult ToResult(TitleGenre titleGenre, Genre genre) => new(
        titleGenre.Id, titleGenre.TitleId, titleGenre.GenreId,
        genre.CanonicalName, genre.Slug, titleGenre.IsDeleted,
        titleGenre.CreatedAt, titleGenre.UpdatedAt);

    internal static SongGenreResult ToResult(SongGenre songGenre, Genre genre) => new(
        songGenre.Id, songGenre.SongId, songGenre.GenreId,
        genre.CanonicalName, genre.Slug, songGenre.IsDeleted,
        songGenre.CreatedAt, songGenre.UpdatedAt);

    private async Task<UseCaseResult<GenreResult>?> ValidateParentAsync(
        Guid? parentGenreId, Guid? genreId, CancellationToken cancellationToken)
    {
        if (parentGenreId is null)
        {
            return null;
        }

        if (parentGenreId == genreId)
        {
            return UseCaseResult<GenreResult>.ValidationFailed(
                "A genre cannot be its own parent.");
        }

        var parent = await genreStore.FindByIdAsync(
            parentGenreId.Value, includeDeleted: false, cancellationToken);
        if (parent is null)
        {
            return UseCaseResult<GenreResult>.NotFound("Parent genre not found.");
        }

        if (parent.ParentGenreId is not null)
        {
            return UseCaseResult<GenreResult>.ValidationFailed(
                "The parent genre is itself a subgenre; maximum depth is two.");
        }

        return null;
    }

    private async Task<UseCaseResult<GenreResult>> ExecuteAsync(
        ActorContext actor, Guid genreId, string operation,
        Action<Genre, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Genre), genreId,
                operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<GenreResult>.Forbidden(ForbiddenMessage);
        }

        var genre = await genreStore.FindByIdAsync(
            genreId, includeDeleted: true, cancellationToken);
        if (genre is null)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Genre), genreId,
                operation, "Genre not found.", cancellationToken);
            return UseCaseResult<GenreResult>.NotFound("Genre not found.");
        }

        if (operation == "restore")
        {
            var nameConflict = await genreStore.FindLiveByNormalizedNameAsync(
                genre.NormalizedCanonicalName, cancellationToken);
            var slugConflict = await genreStore.FindLiveBySlugAsync(
                genre.Slug, cancellationToken);
            if ((nameConflict is not null && nameConflict.Id != genre.Id) ||
                (slugConflict is not null && slugConflict.Id != genre.Id))
            {
                return UseCaseResult<GenreResult>.Conflict(
                    "A live genre with the same canonical name or slug already exists.");
            }

            if (genre.ParentGenreId is not null &&
                await genreStore.FindByIdAsync(
                    genre.ParentGenreId.Value, includeDeleted: false, cancellationToken) is null)
            {
                return UseCaseResult<GenreResult>.Conflict(
                    "Restore the parent genre before restoring this subgenre.");
            }
        }

        var beforeJson = GenreSnapshot.Serialize(genre);
        try
        {
            mutate(genre, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Genre), genreId,
                operation, exception.Message, cancellationToken);
            return UseCaseResult<GenreResult>.ValidationFailed(exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Genre), genre.Id,
            operation, beforeJson, GenreSnapshot.Serialize(genre),
            () => GenreResult.From(genre), cancellationToken);
    }

    private async Task<UseCaseResult<GenreAliasResult>> ExecuteAliasAsync(
        ActorContext actor, Guid genreAliasId, string operation,
        Action<GenreAlias, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(GenreAlias),
                genreAliasId, operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<GenreAliasResult>.Forbidden(ForbiddenMessage);
        }

        var alias = await genreStore.FindAliasByIdAsync(
            genreAliasId, includeDeleted: true, cancellationToken);
        if (alias is null)
        {
            return UseCaseResult<GenreAliasResult>.NotFound("Genre alias not found.");
        }

        if (operation == "restore")
        {
            if (await genreStore.FindByIdAsync(
                    alias.GenreId, includeDeleted: false, cancellationToken) is null)
            {
                return UseCaseResult<GenreAliasResult>.Conflict(
                    "Restore the parent genre before restoring this alias.");
            }

            var existingAliases = await genreStore.ListAliasesAsync(
                alias.GenreId, cancellationToken);
            var canonicalConflict = await genreStore.FindLiveByNormalizedNameAsync(
                alias.NormalizedAlias, cancellationToken);
            if (existingAliases.Any(item => item.Id != alias.Id &&
                    item.NormalizedAlias == alias.NormalizedAlias) ||
                (canonicalConflict is not null && canonicalConflict.Id != alias.GenreId))
            {
                return UseCaseResult<GenreAliasResult>.Conflict(
                    "A live alias or canonical genre name already uses this normalized value.");
            }
        }

        var beforeJson = GenreSnapshot.Serialize(alias);
        try
        {
            mutate(alias, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<GenreAliasResult>.ValidationFailed(exception.Message);
        }

        var ambiguousCount = await genreStore.CountLiveAliasesWithNormalizedAsync(
            alias.NormalizedAlias, alias.GenreId, cancellationToken);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(GenreAlias), alias.Id,
            operation, beforeJson, GenreSnapshot.Serialize(alias),
            () => ToResult(alias, ambiguousCount > 0), cancellationToken);
    }

    private async Task<UseCaseResult<TitleGenreResult>> ExecuteTitleGenreAsync(
        ActorContext actor, Guid titleGenreId, string operation,
        Action<TitleGenre, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(TitleGenre),
                titleGenreId, operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<TitleGenreResult>.Forbidden(ForbiddenMessage);
        }

        var titleGenre = await genreStore.FindTitleGenreByIdAsync(
            titleGenreId, includeDeleted: true, cancellationToken);
        if (titleGenre is null)
        {
            return UseCaseResult<TitleGenreResult>.NotFound("Title genre not found.");
        }

        var genre = await genreStore.FindByIdAsync(
            titleGenre.GenreId, includeDeleted: true, cancellationToken);
        var beforeJson = GenreSnapshot.Serialize(titleGenre);
        try
        {
            mutate(titleGenre, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<TitleGenreResult>.ValidationFailed(exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(TitleGenre),
            titleGenre.Id, operation, beforeJson, GenreSnapshot.Serialize(titleGenre),
            () => ToResult(titleGenre, genre!), cancellationToken);
    }

    private async Task<UseCaseResult<SongGenreResult>> ExecuteSongGenreAsync(
        ActorContext actor, Guid songGenreId, string operation,
        Action<SongGenre, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(SongGenre),
                songGenreId, operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<SongGenreResult>.Forbidden(ForbiddenMessage);
        }

        var songGenre = await genreStore.FindSongGenreByIdAsync(
            songGenreId, includeDeleted: true, cancellationToken);
        if (songGenre is null)
        {
            return UseCaseResult<SongGenreResult>.NotFound("Song genre not found.");
        }

        var genre = await genreStore.FindByIdAsync(
            songGenre.GenreId, includeDeleted: true, cancellationToken);
        var beforeJson = GenreSnapshot.Serialize(songGenre);
        try
        {
            mutate(songGenre, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<SongGenreResult>.ValidationFailed(exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(SongGenre),
            songGenre.Id, operation, beforeJson, GenreSnapshot.Serialize(songGenre),
            () => ToResult(songGenre, genre!), cancellationToken);
    }
}

public sealed class GenreQueryHandlers(
    IGenreStore genreStore, ITitleStore titleStore, ISongStore songStore)
{
    /// <summary>Public listing shows active Genres only; Admin also sees inactive.</summary>
    public async Task<UseCaseResult<IReadOnlyList<GenreResult>>> HandleAsync(
        ListGenresQuery query, CancellationToken cancellationToken)
    {
        var genres = await genreStore.ListAsync(
            includeInactive: query.Actor?.IsAdmin == true, cancellationToken,
            includeDeleted: query.Actor?.IsAdmin == true && query.IncludeDeleted);
        return UseCaseResult<IReadOnlyList<GenreResult>>.Success(
            genres.Select(GenreResult.From).ToList());
    }

    public async Task<UseCaseResult<GenreResult>> HandleAsync(
        GetGenreQuery query, CancellationToken cancellationToken)
    {
        var genre = await genreStore.FindByIdAsync(
            query.GenreId, includeDeleted: false, cancellationToken);
        if (genre is null || (query.Actor?.IsAdmin != true && !genre.IsActive))
        {
            return UseCaseResult<GenreResult>.NotFound("Genre not found.");
        }

        return UseCaseResult<GenreResult>.Success(GenreResult.From(genre));
    }

    public async Task<UseCaseResult<IReadOnlyList<GenreAliasResult>>> HandleAsync(
        ListGenreAliasesQuery query, CancellationToken cancellationToken)
    {
        var genre = await genreStore.FindByIdAsync(
            query.GenreId,
            includeDeleted: query.Actor?.IsAdmin == true && query.IncludeDeleted,
            cancellationToken);
        if (genre is null || (query.Actor?.IsAdmin != true && !genre.IsActive))
        {
            return UseCaseResult<IReadOnlyList<GenreAliasResult>>.NotFound(
                "Genre not found.");
        }

        var aliases = await genreStore.ListAliasesAsync(
            query.GenreId, cancellationToken,
            includeDeleted: query.Actor?.IsAdmin == true && query.IncludeDeleted);
        var ambiguousNames = aliases.Count == 0
            ? new HashSet<string>(StringComparer.Ordinal)
            : await genreStore.ListAmbiguousAliasNamesAsync(
                aliases.Select(alias => alias.NormalizedAlias).Distinct().ToArray(),
                query.GenreId, cancellationToken);
        var results = aliases
            .Select(alias => GenreCommandHandlers.ToResult(
                alias, ambiguousNames.Contains(alias.NormalizedAlias)))
            .ToList();

        return UseCaseResult<IReadOnlyList<GenreAliasResult>>.Success(results);
    }

    /// <summary>
    /// Genres of a Title. Publicly the Title must be Published and only
    /// active genres are listed (P2-14/P2-18 visibility).
    /// </summary>
    public async Task<UseCaseResult<IReadOnlyList<TitleGenreResult>>> HandleAsync(
        ListTitleGenresQuery query, CancellationToken cancellationToken)
    {
        var isAdmin = query.Actor?.IsAdmin == true;
        var title = await titleStore.FindByIdAsync(
            query.TitleId, includeDeleted: false, cancellationToken);
        if (title is null || (!isAdmin && title.Status != CatalogStatus.Published))
        {
            return UseCaseResult<IReadOnlyList<TitleGenreResult>>.NotFound(
                "Title not found.");
        }

        var assignments = await genreStore.ListTitleGenresAsync(
            query.TitleId, cancellationToken);
        var results = new List<TitleGenreResult>();
        foreach (var assignment in assignments)
        {
            var genre = await genreStore.FindByIdAsync(
                assignment.GenreId, includeDeleted: false, cancellationToken);
            if (genre is null || (!isAdmin && !genre.IsActive))
            {
                continue;
            }

            results.Add(GenreCommandHandlers.ToResult(assignment, genre));
        }

        return UseCaseResult<IReadOnlyList<TitleGenreResult>>.Success(results);
    }

    /// <summary>
    /// Genres of a Song, independent of any Title classification.
    /// Publicly the Song must be Published and only active genres show.
    /// </summary>
    public async Task<UseCaseResult<IReadOnlyList<SongGenreResult>>> HandleAsync(
        ListSongGenresQuery query, CancellationToken cancellationToken)
    {
        var isAdmin = query.Actor?.IsAdmin == true;
        var song = await songStore.FindByIdAsync(
            query.SongId, includeDeleted: false, cancellationToken);
        if (song is null || (!isAdmin && song.Status != CatalogStatus.Published))
        {
            return UseCaseResult<IReadOnlyList<SongGenreResult>>.NotFound(
                "Song not found.");
        }

        var assignments = await genreStore.ListSongGenresAsync(
            query.SongId, cancellationToken);
        var results = new List<SongGenreResult>();
        foreach (var assignment in assignments)
        {
            var genre = await genreStore.FindByIdAsync(
                assignment.GenreId, includeDeleted: false, cancellationToken);
            if (genre is null || (!isAdmin && !genre.IsActive))
            {
                continue;
            }

            results.Add(GenreCommandHandlers.ToResult(assignment, genre));
        }

        return UseCaseResult<IReadOnlyList<SongGenreResult>>.Success(results);
    }
}
