using System.Text.Json;
using Rockpedia.Application.Artists;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.LineUps;

public sealed record LineUpResult(
    Guid Id, Guid ArtistId, string Name, string? Differentiator, string DisplayName,
    PartialDateResult? StartDate, PartialDateResult? EndDate,
    bool HasChronologyWarning, string Status, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? FirstPublishedAt, DateTimeOffset? PublishedAt)
{
    public static LineUpResult From(LineUp lineUp) => new(
        lineUp.Id, lineUp.ArtistId, lineUp.Name, lineUp.Differentiator, lineUp.DisplayName,
        PartialDateResult.From(lineUp.StartDate), PartialDateResult.From(lineUp.EndDate),
        lineUp.HasDefiniteChronologyWarning, lineUp.Status.ToStorageValue(), lineUp.IsDeleted,
        lineUp.CreatedAt, lineUp.UpdatedAt, lineUp.FirstPublishedAt, lineUp.PublishedAt);
}

/// <summary>Name null creates an undesignated line-up named from its dates.</summary>
public sealed record CreateLineUpCommand(
    ActorContext Actor, Guid ArtistId, string? Name,
    PartialDateInput? StartDate, PartialDateInput? EndDate);
public sealed record RenameLineUpCommand(ActorContext Actor, Guid LineUpId, string Name);
public sealed record SetLineUpDatesCommand(
    ActorContext Actor, Guid LineUpId, PartialDateInput? StartDate, PartialDateInput? EndDate);
public sealed record SetLineUpDifferentiatorCommand(
    ActorContext Actor, Guid LineUpId, string? Differentiator);
public sealed record PublishLineUpCommand(ActorContext Actor, Guid LineUpId);
public sealed record ArchiveLineUpCommand(ActorContext Actor, Guid LineUpId);
public sealed record RepublishLineUpCommand(ActorContext Actor, Guid LineUpId);
public sealed record SoftDeleteLineUpCommand(ActorContext Actor, Guid LineUpId);
public sealed record RestoreLineUpCommand(ActorContext Actor, Guid LineUpId);
public sealed record GetLineUpQuery(ActorContext? Actor, Guid LineUpId);
public sealed record ListArtistLineUpsQuery(ActorContext? Actor, Guid ArtistId);

public interface ILineUpStore
{
    Task<LineUp?> FindByIdAsync(Guid lineUpId, bool includeDeleted, CancellationToken cancellationToken);
    void Add(LineUp lineUp);
    Task<IReadOnlyList<LineUp>> ListByArtistAsync(
        Guid artistId, bool includeUnpublished, CancellationToken cancellationToken);
}

internal static class LineUpSnapshot
{
    public static string Serialize(LineUp lineUp) => JsonSerializer.Serialize(new
    {
        id = lineUp.Id, artistId = lineUp.ArtistId, name = lineUp.Name,
        differentiator = lineUp.Differentiator,
        startDate = lineUp.StartDate?.Value,
        startDatePrecision = lineUp.StartDate?.PrecisionStorageValue,
        endDate = lineUp.EndDate?.Value,
        endDatePrecision = lineUp.EndDate?.PrecisionStorageValue,
        status = lineUp.Status.ToStorageValue(), isDeleted = lineUp.IsDeleted,
        createdAt = lineUp.CreatedAt, updatedAt = lineUp.UpdatedAt,
        firstPublishedAt = lineUp.FirstPublishedAt, publishedAt = lineUp.PublishedAt,
    });
}

/// <summary>
/// Line-up write use cases. Q6 chronology problems surface as
/// <see cref="LineUpResult.HasChronologyWarning"/> and never block saving.
/// </summary>
public sealed class LineUpCommandHandlers(
    ILineUpStore lineUpStore,
    IArtistStore artistStore,
    ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<UseCaseResult<LineUpResult>> HandleAsync(
        CreateLineUpCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<LineUpResult>.Forbidden(
                "Only an Admin can create catalog records.");
        }

        var artist = await artistStore.FindByIdAsync(
            command.ArtistId, includeDeleted: false, cancellationToken);
        if (artist is null)
        {
            return UseCaseResult<LineUpResult>.NotFound("Artist not found.");
        }

        LineUp lineUp;
        try
        {
            var now = timeProvider.GetUtcNow();
            lineUp = string.IsNullOrWhiteSpace(command.Name)
                ? LineUp.CreateUndesignated(
                    command.ArtistId,
                    command.StartDate?.ToPartialDate()
                        ?? throw new DomainException(
                            "An undesignated line-up requires start and end dates."),
                    command.EndDate?.ToPartialDate()
                        ?? throw new DomainException(
                            "An undesignated line-up requires start and end dates."),
                    now)
                : LineUp.Create(
                    command.ArtistId, command.Name,
                    command.StartDate?.ToPartialDate(),
                    command.EndDate?.ToPartialDate(), now);
        }
        catch (DomainException exception)
        {
            return UseCaseResult<LineUpResult>.ValidationFailed(exception.Message);
        }

        lineUpStore.Add(lineUp);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(LineUp), lineUp.Id,
            "create", beforeJson: null, LineUpSnapshot.Serialize(lineUp),
            () => LineUpResult.From(lineUp), cancellationToken);
    }

    public Task<UseCaseResult<LineUpResult>> HandleAsync(
        RenameLineUpCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.LineUpId, "rename",
            (lineUp, now) => lineUp.Rename(command.Name, now), cancellationToken);

    public Task<UseCaseResult<LineUpResult>> HandleAsync(
        SetLineUpDatesCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.LineUpId, "set_dates",
            (lineUp, now) => lineUp.SetDates(
                command.StartDate?.ToPartialDate(), command.EndDate?.ToPartialDate(), now),
            cancellationToken);

    public Task<UseCaseResult<LineUpResult>> HandleAsync(
        SetLineUpDifferentiatorCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.LineUpId, "set_differentiator",
            (lineUp, now) =>
            {
                if (string.IsNullOrWhiteSpace(command.Differentiator))
                {
                    lineUp.ClearDifferentiator(now);
                }
                else
                {
                    lineUp.SetDifferentiator(command.Differentiator, now);
                }
            },
            cancellationToken);

    public Task<UseCaseResult<LineUpResult>> HandleAsync(
        PublishLineUpCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.LineUpId, "publish",
            (lineUp, now) => lineUp.Publish(now), cancellationToken);

    public Task<UseCaseResult<LineUpResult>> HandleAsync(
        ArchiveLineUpCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.LineUpId, "archive",
            (lineUp, now) => lineUp.Archive(now), cancellationToken);

    public Task<UseCaseResult<LineUpResult>> HandleAsync(
        RepublishLineUpCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.LineUpId, "republish",
            (lineUp, now) => lineUp.Republish(now), cancellationToken);

    public Task<UseCaseResult<LineUpResult>> HandleAsync(
        SoftDeleteLineUpCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.LineUpId, "soft_delete",
            (lineUp, now) => lineUp.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<LineUpResult>> HandleAsync(
        RestoreLineUpCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.LineUpId, "restore",
            (lineUp, now) => lineUp.Restore(now), cancellationToken);

    private async Task<UseCaseResult<LineUpResult>> ExecuteAsync(
        ActorContext actor, Guid lineUpId, string operation,
        Action<LineUp, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(LineUp), lineUpId,
                operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<LineUpResult>.Forbidden(
                "Only an Admin can change catalog records.");
        }

        var lineUp = await lineUpStore.FindByIdAsync(
            lineUpId, includeDeleted: true, cancellationToken);
        if (lineUp is null)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(LineUp), lineUpId,
                operation, "Line-up not found.", cancellationToken);
            return UseCaseResult<LineUpResult>.NotFound("Line-up not found.");
        }

        var beforeJson = LineUpSnapshot.Serialize(lineUp);
        try
        {
            mutate(lineUp, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(LineUp), lineUpId,
                operation, exception.Message, cancellationToken);
            return UseCaseResult<LineUpResult>.ValidationFailed(exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(LineUp), lineUp.Id,
            operation, beforeJson, LineUpSnapshot.Serialize(lineUp),
            () => LineUpResult.From(lineUp), cancellationToken);
    }
}

public sealed class LineUpQueryHandlers(ILineUpStore lineUpStore)
{
    public async Task<UseCaseResult<LineUpResult>> HandleAsync(
        GetLineUpQuery query, CancellationToken cancellationToken)
    {
        var lineUp = await lineUpStore.FindByIdAsync(
            query.LineUpId, includeDeleted: false, cancellationToken);
        if (lineUp is null ||
            (query.Actor?.IsAdmin != true && lineUp.Status != CatalogStatus.Published))
        {
            return UseCaseResult<LineUpResult>.NotFound("Line-up not found.");
        }

        return UseCaseResult<LineUpResult>.Success(LineUpResult.From(lineUp));
    }

    public async Task<UseCaseResult<IReadOnlyList<LineUpResult>>> HandleAsync(
        ListArtistLineUpsQuery query, CancellationToken cancellationToken)
    {
        var items = await lineUpStore.ListByArtistAsync(
            query.ArtistId, includeUnpublished: query.Actor?.IsAdmin == true, cancellationToken);
        return UseCaseResult<IReadOnlyList<LineUpResult>>.Success(
            items.Select(LineUpResult.From).ToList());
    }
}
