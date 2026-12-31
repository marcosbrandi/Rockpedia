using Rockpedia.Application.Common;
using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.Artists;

/// <summary>
/// Artist write use cases, the reference vertical slice for slice 2.
/// Shared-catalog writes are Admin-only (P2-14); every successful mutation
/// commits together with its Q9 audit event, and failed attempts against
/// an existing record are audit-logged as failed.
/// </summary>
public sealed class ArtistCommandHandlers(
    IArtistStore artistStore,
    ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<UseCaseResult<ArtistResult>> HandleAsync(
        CreateArtistCommand command,
        CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<ArtistResult>.Forbidden(
                "Only an Admin can create catalog records.");
        }

        Artist artist;
        try
        {
            artist = Artist.Create(
                command.Name, timeProvider.GetUtcNow(),
                command.OriginCountryCode, command.OriginCity,
                command.FormedDate?.ToPartialDate(),
                command.EndedDate?.ToPartialDate(), command.Biography,
                command.Type is null ? ArtistType.Band : ArtistTypeExtensions.Parse(command.Type));
        }
        catch (DomainException exception)
        {
            return UseCaseResult<ArtistResult>.ValidationFailed(exception.Message);
        }

        artistStore.Add(artist);
        return await CommitAsync(command.Actor, artist, "create", beforeJson: null, cancellationToken);
    }

    public Task<UseCaseResult<ArtistResult>> HandleAsync(
        RenameArtistCommand command,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            command.Actor,
            command.ArtistId,
            "rename",
            (artist, now) => artist.Rename(command.Name, now),
            cancellationToken);

    public Task<UseCaseResult<ArtistResult>> HandleAsync(
        UpdateArtistDetailsCommand command,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            command.Actor,
            command.ArtistId,
            "update_details",
            (artist, now) => artist.UpdateDescriptiveFields(
                command.OriginCountryCode, command.OriginCity,
                command.FormedDate?.ToPartialDate(),
                command.EndedDate?.ToPartialDate(), command.Biography, now),
            cancellationToken);

    public Task<UseCaseResult<ArtistResult>> HandleAsync(
        PublishArtistCommand command,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            command.Actor,
            command.ArtistId,
            "publish",
            (artist, now) => artist.Publish(now),
            cancellationToken);

    public Task<UseCaseResult<ArtistResult>> HandleAsync(
        ArchiveArtistCommand command,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            command.Actor,
            command.ArtistId,
            "archive",
            (artist, now) => artist.Archive(now),
            cancellationToken);

    public Task<UseCaseResult<ArtistResult>> HandleAsync(
        RepublishArtistCommand command,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            command.Actor,
            command.ArtistId,
            "republish",
            (artist, now) => artist.Republish(now),
            cancellationToken);

    public Task<UseCaseResult<ArtistResult>> HandleAsync(
        SoftDeleteArtistCommand command,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            command.Actor,
            command.ArtistId,
            "soft_delete",
            (artist, now) => artist.SoftDelete(now),
            cancellationToken);

    public Task<UseCaseResult<ArtistResult>> HandleAsync(
        RestoreArtistCommand command,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            command.Actor,
            command.ArtistId,
            "restore",
            (artist, now) => artist.Restore(now),
            cancellationToken);

    private async Task<UseCaseResult<ArtistResult>> ExecuteAsync(
        ActorContext actor,
        Guid artistId,
        string operation,
        Action<Artist, DateTimeOffset> mutate,
        CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await RecordFailureAsync(actor, artistId, operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<ArtistResult>.Forbidden(
                "Only an Admin can change catalog records.");
        }

        var artist = await artistStore.FindByIdAsync(
            artistId, includeDeleted: true, cancellationToken);
        if (artist is null)
        {
            await RecordFailureAsync(actor, artistId, operation, "Artist not found.", cancellationToken);
            return UseCaseResult<ArtistResult>.NotFound("Artist not found.");
        }

        var beforeJson = ArtistSnapshot.Serialize(artist);
        try
        {
            mutate(artist, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await RecordFailureAsync(actor, artistId, operation, exception.Message, cancellationToken);
            return UseCaseResult<ArtistResult>.ValidationFailed(exception.Message);
        }

        return await CommitAsync(actor, artist, operation, beforeJson, cancellationToken);
    }

    private async Task<UseCaseResult<ArtistResult>> CommitAsync(
        ActorContext actor,
        Artist artist,
        string operation,
        string? beforeJson,
        CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.CommitAsync(
                new AuditEntry(
                    actor,
                    timeProvider.GetUtcNow(),
                    EntityType: nameof(Artist),
                    artist.Id,
                    operation,
                    beforeJson,
                    ArtistSnapshot.Serialize(artist),
                    AuditOutcome.Succeeded,
                    FailureReason: null),
                cancellationToken);
        }
        catch (ConcurrencyConflictException exception)
        {
            return UseCaseResult<ArtistResult>.Conflict(exception.Message);
        }
        catch (CatalogConflictException exception)
        {
            return UseCaseResult<ArtistResult>.Conflict(exception.Message);
        }

        return UseCaseResult<ArtistResult>.Success(ArtistResult.From(artist));
    }

    private async Task RecordFailureAsync(
        ActorContext actor,
        Guid artistId,
        string operation,
        string failureReason,
        CancellationToken cancellationToken)
    {
        if (artistId == Guid.Empty ||
            actor.CorrelationId == Guid.Empty ||
            string.IsNullOrWhiteSpace(actor.ActorId))
        {
            return;
        }

        try
        {
            await unitOfWork.RecordFailedAttemptAsync(
                new AuditEntry(
                    actor,
                    timeProvider.GetUtcNow(),
                    EntityType: nameof(Artist),
                    artistId,
                    operation,
                    BeforeJson: null,
                    AfterJson: null,
                    AuditOutcome.Failed,
                    failureReason),
                cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Best effort: a failed-attempt audit write must not mask the
            // original use-case outcome.
        }
    }
}
