using System.Text.Json;
using Rockpedia.Application.Artists;
using Rockpedia.Application.Common;
using Rockpedia.Application.Genres;
using Rockpedia.Application.LineUps;
using Rockpedia.Application.TitleTypes;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.Titles;

public sealed record TitleResult(
    Guid Id, Guid ArtistId, Guid TitleTypeId, string Name,
    PartialDateResult? OriginalReleaseDate, string? Description,
    string Status, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? FirstPublishedAt, DateTimeOffset? PublishedAt,
    Guid? MergedIntoId = null, Guid? LineUpId = null)
{
    public static TitleResult From(Title title) => new(
        title.Id, title.ArtistId, title.TitleTypeId, title.Name,
        PartialDateResult.From(title.OriginalReleaseDate), title.Description,
        title.Status.ToStorageValue(), title.IsDeleted,
        title.CreatedAt, title.UpdatedAt, title.FirstPublishedAt, title.PublishedAt,
        title.MergedIntoId, title.LineUpId);
}

public sealed record CreateTitleCommand(
    ActorContext Actor, Guid ArtistId, Guid TitleTypeId, string Name,
    PartialDateInput? OriginalReleaseDate = null, string? Description = null);
public sealed record RenameTitleCommand(ActorContext Actor, Guid TitleId, string Name);
public sealed record UpdateTitleDetailsCommand(
    ActorContext Actor, Guid TitleId,
    PartialDateInput? OriginalReleaseDate, string? Description);
public sealed record ChangeTitleTypeCommand(
    ActorContext Actor, Guid TitleId, Guid TitleTypeId);
public sealed record SetTitleLineUpCommand(ActorContext Actor, Guid TitleId, Guid? LineUpId);

/// <summary>
/// Publishing with an unpublished Artist requires explicit Admin
/// confirmation (P2-13): it warns, it does not block.
/// </summary>
public sealed record PublishTitleCommand(
    ActorContext Actor, Guid TitleId, bool ConfirmUnpublishedArtist = false);
public sealed record ArchiveTitleCommand(ActorContext Actor, Guid TitleId);
public sealed record RepublishTitleCommand(ActorContext Actor, Guid TitleId);
public sealed record SoftDeleteTitleCommand(ActorContext Actor, Guid TitleId);
public sealed record RestoreTitleCommand(ActorContext Actor, Guid TitleId);
public sealed record GetTitleQuery(ActorContext? Actor, Guid TitleId);
/// <summary>
/// Title search; genre filtering is direct through TitleGenre (step 3.3):
/// multiple genres match OR by default, AND when MatchAllGenres is set,
/// and a selected parent includes its subgenres unless IncludeSubgenres
/// is turned off.
/// </summary>
public sealed record SearchTitlesQuery(
    ActorContext? Actor, string? SearchTerm, Guid? ArtistId, int Page, int PageSize,
    IReadOnlyList<Guid>? GenreIds = null, bool MatchAllGenres = false,
    bool IncludeSubgenres = true);
public sealed record SearchTitlesResult(
    IReadOnlyList<TitleResult> Items, int Page, int PageSize, int TotalCount);

public interface ITitleStore
{
    Task<Title?> FindByIdAsync(Guid titleId, bool includeDeleted, CancellationToken cancellationToken);
    void Add(Title title);
    Task<(IReadOnlyList<Title> Items, int TotalCount)> SearchAsync(
        string? searchTerm, Guid? artistId, bool includeUnpublished,
        int page, int pageSize, CancellationToken cancellationToken,
        IReadOnlyList<IReadOnlyList<Guid>>? genreGroups = null,
        bool matchAllGenres = false);
}

internal static class TitleSnapshot
{
    public static string Serialize(Title title) => JsonSerializer.Serialize(new
    {
        id = title.Id, artistId = title.ArtistId, titleTypeId = title.TitleTypeId,
        name = title.Name,
        originalReleaseDate = title.OriginalReleaseDate?.Value,
        originalReleaseDatePrecision =
            title.OriginalReleaseDate?.PrecisionStorageValue,
        // Q9 redaction: long text is audited by length only.
        descriptionLength = title.Description?.Length,
        lineUpId = title.LineUpId,
        status = title.Status.ToStorageValue(),
        isDeleted = title.IsDeleted, createdAt = title.CreatedAt, updatedAt = title.UpdatedAt,
        firstPublishedAt = title.FirstPublishedAt, publishedAt = title.PublishedAt,
    });
}

/// <summary>Title write use cases; each Title has exactly one Artist.</summary>
public sealed class TitleCommandHandlers(
    ITitleStore titleStore,
    IArtistStore artistStore,
    ITitleTypeStore titleTypeStore,
    ILineUpStore lineUpStore,
    ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<UseCaseResult<TitleResult>> HandleAsync(
        CreateTitleCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<TitleResult>.Forbidden(
                "Only an Admin can create catalog records.");
        }

        var artist = await artistStore.FindByIdAsync(
            command.ArtistId, includeDeleted: false, cancellationToken);
        if (artist is null)
        {
            return UseCaseResult<TitleResult>.NotFound("Artist not found.");
        }

        var titleType = await titleTypeStore.FindByIdAsync(
            command.TitleTypeId, includeDeleted: false, cancellationToken);
        if (titleType is null)
        {
            return UseCaseResult<TitleResult>.NotFound("Title type not found.");
        }

        if (!titleType.IsActive)
        {
            return UseCaseResult<TitleResult>.ValidationFailed(
                "The title type is inactive.");
        }

        Title title;
        try
        {
            title = Title.Create(
                command.ArtistId, command.TitleTypeId, command.Name,
                timeProvider.GetUtcNow(),
                command.OriginalReleaseDate?.ToPartialDate(), command.Description);
        }
        catch (DomainException exception)
        {
            return UseCaseResult<TitleResult>.ValidationFailed(exception.Message);
        }

        titleStore.Add(title);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(Title), title.Id,
            "create", beforeJson: null, TitleSnapshot.Serialize(title),
            () => TitleResult.From(title), cancellationToken);
    }

    public Task<UseCaseResult<TitleResult>> HandleAsync(
        RenameTitleCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.TitleId, "rename",
            (title, now) => title.Rename(command.Name, now), cancellationToken);

    public Task<UseCaseResult<TitleResult>> HandleAsync(
        UpdateTitleDetailsCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.TitleId, "update_details",
            (title, now) => title.UpdateDescriptiveFields(
                command.OriginalReleaseDate?.ToPartialDate(),
                command.Description, now),
            cancellationToken);

    public async Task<UseCaseResult<TitleResult>> HandleAsync(
        ChangeTitleTypeCommand command, CancellationToken cancellationToken)
    {
        var titleType = await titleTypeStore.FindByIdAsync(
            command.TitleTypeId, includeDeleted: false, cancellationToken);
        if (titleType is null)
        {
            return UseCaseResult<TitleResult>.NotFound("Title type not found.");
        }

        if (!titleType.IsActive)
        {
            return UseCaseResult<TitleResult>.ValidationFailed("The title type is inactive.");
        }

        return await ExecuteAsync(command.Actor, command.TitleId, "change_title_type",
            (title, now) => title.ChangeTitleType(command.TitleTypeId, now), cancellationToken);
    }

    public async Task<UseCaseResult<TitleResult>> HandleAsync(
        SetTitleLineUpCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(Title), command.TitleId,
                "set_line_up", "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<TitleResult>.Forbidden("Only an Admin can change catalog records.");
        }

        var title = await titleStore.FindByIdAsync(command.TitleId, includeDeleted: true, cancellationToken);
        if (title is null || title.IsDeleted)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(Title), command.TitleId,
                "set_line_up", "Title not found.", cancellationToken);
            return UseCaseResult<TitleResult>.NotFound("Title not found.");
        }

        LineUp? lineUp = null;
        if (command.LineUpId is not null)
        {
            lineUp = await lineUpStore.FindByIdAsync(command.LineUpId.Value, includeDeleted: false, cancellationToken);
            if (lineUp is null)
            {
                await CatalogUseCaseSupport.RecordFailureAsync(
                    unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(Title), command.TitleId,
                    "set_line_up", "Line-up not found.", cancellationToken);
                return UseCaseResult<TitleResult>.NotFound("Line-up not found.");
            }
            if (lineUp.ArtistId != title.ArtistId)
            {
                const string message = "The Line-up must belong to the same Artist as the Title.";
                await CatalogUseCaseSupport.RecordFailureAsync(
                    unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(Title), command.TitleId,
                    "set_line_up", message, cancellationToken);
                return UseCaseResult<TitleResult>.ValidationFailed(message);
            }
        }

        var beforeJson = TitleSnapshot.Serialize(title);
        var now = timeProvider.GetUtcNow();
        if (lineUp is null) title.ClearLineUp(now);
        else title.AssignLineUp(lineUp.Id, lineUp.ArtistId, now);

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(Title), title.Id,
            "set_line_up", beforeJson, TitleSnapshot.Serialize(title),
            () => TitleResult.From(title), cancellationToken);
    }

    public async Task<UseCaseResult<TitleResult>> HandleAsync(
        PublishTitleCommand command, CancellationToken cancellationToken)
    {
        if (command.Actor.IsAdmin && !command.ConfirmUnpublishedArtist)
        {
            var title = await titleStore.FindByIdAsync(
                command.TitleId, includeDeleted: false, cancellationToken);
            if (title is not null)
            {
                var artist = await artistStore.FindByIdAsync(
                    title.ArtistId, includeDeleted: false, cancellationToken);
                if (artist is not null && artist.Status != CatalogStatus.Published)
                {
                    return UseCaseResult<TitleResult>.ValidationFailed(
                        "The Artist is not published. Confirm to publish the Title anyway.");
                }
            }
        }

        return await ExecuteAsync(command.Actor, command.TitleId, "publish",
            (title, now) => title.Publish(now), cancellationToken);
    }

    public Task<UseCaseResult<TitleResult>> HandleAsync(
        ArchiveTitleCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.TitleId, "archive",
            (title, now) => title.Archive(now), cancellationToken);

    public Task<UseCaseResult<TitleResult>> HandleAsync(
        RepublishTitleCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.TitleId, "republish",
            (title, now) => title.Republish(now), cancellationToken);

    public Task<UseCaseResult<TitleResult>> HandleAsync(
        SoftDeleteTitleCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.TitleId, "soft_delete",
            (title, now) => title.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<TitleResult>> HandleAsync(
        RestoreTitleCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.TitleId, "restore",
            (title, now) => title.Restore(now), cancellationToken);

    private async Task<UseCaseResult<TitleResult>> ExecuteAsync(
        ActorContext actor, Guid titleId, string operation,
        Action<Title, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Title), titleId,
                operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<TitleResult>.Forbidden(
                "Only an Admin can change catalog records.");
        }

        var title = await titleStore.FindByIdAsync(titleId, includeDeleted: true, cancellationToken);
        if (title is null)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Title), titleId,
                operation, "Title not found.", cancellationToken);
            return UseCaseResult<TitleResult>.NotFound("Title not found.");
        }

        var beforeJson = TitleSnapshot.Serialize(title);
        try
        {
            mutate(title, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Title), titleId,
                operation, exception.Message, cancellationToken);
            return UseCaseResult<TitleResult>.ValidationFailed(exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Title), title.Id,
            operation, beforeJson, TitleSnapshot.Serialize(title),
            () => TitleResult.From(title), cancellationToken);
    }
}

public sealed class TitleQueryHandlers(ITitleStore titleStore, IGenreStore? genreStore = null)
{
    public async Task<UseCaseResult<TitleResult>> HandleAsync(
        GetTitleQuery query, CancellationToken cancellationToken)
    {
        var title = await titleStore.FindByIdAsync(
            query.TitleId, includeDeleted: true, cancellationToken);
        if (title is null)
        {
            return UseCaseResult<TitleResult>.NotFound("Title not found.");
        }

        if (title.MergedIntoId is not null)
        {
            var redirect = await CatalogUseCaseSupport.ResolveMergeRedirectAsync(
                title,
                candidate => candidate.MergedIntoId,
                id => titleStore.FindByIdAsync(id, includeDeleted: true, cancellationToken),
                cancellationToken);
            if (redirect is null || redirect.Value.Survivor.IsDeleted ||
                (query.Actor?.IsAdmin != true &&
                 redirect.Value.Survivor.Status != CatalogStatus.Published))
            {
                return UseCaseResult<TitleResult>.NotFound("Title not found.");
            }

            return UseCaseResult<TitleResult>.Success(
                TitleResult.From(title) with
                {
                    MergedIntoId = redirect.Value.SurvivorId,
                });
        }

        if (title.IsDeleted ||
            (query.Actor?.IsAdmin != true && title.Status != CatalogStatus.Published))
        {
            return UseCaseResult<TitleResult>.NotFound("Title not found.");
        }

        return UseCaseResult<TitleResult>.Success(TitleResult.From(title));
    }

    public async Task<UseCaseResult<SearchTitlesResult>> HandleAsync(
        SearchTitlesQuery query, CancellationToken cancellationToken)
    {
        if (!CatalogUseCaseSupport.IsValidPage(query.Page, query.PageSize))
        {
            return UseCaseResult<SearchTitlesResult>.ValidationFailed(
                "Page must be at least 1 and page size between 1 and 100.");
        }

        var genreGroups = await GenreFilterExpansion.ExpandAsync(
            genreStore, query.GenreIds, query.IncludeSubgenres, cancellationToken);
        var (items, totalCount) = await titleStore.SearchAsync(
            string.IsNullOrWhiteSpace(query.SearchTerm) ? null : query.SearchTerm.Trim(),
            query.ArtistId,
            includeUnpublished: query.Actor?.IsAdmin == true,
            query.Page, query.PageSize, cancellationToken,
            genreGroups, query.MatchAllGenres);
        return UseCaseResult<SearchTitlesResult>.Success(new SearchTitlesResult(
            items.Select(TitleResult.From).ToList(), query.Page, query.PageSize, totalCount));
    }
}
