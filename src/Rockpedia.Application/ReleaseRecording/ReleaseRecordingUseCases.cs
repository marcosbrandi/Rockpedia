using System.Text.Json;
using Rockpedia.Application.Artists;
using Rockpedia.Application.Common;
using Rockpedia.Application.Credits;
using Rockpedia.Application.Persons;
using Rockpedia.Application.Roles;
using Rockpedia.Application.Songs;
using Rockpedia.Application.Titles;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.Releases;

public sealed record RecordingResult(
    Guid Id, Guid SongId, string? DisplayName,
    PartialDateResult? RecordingDate, string? RecordingLocation,
    string Status, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? FirstPublishedAt, DateTimeOffset? PublishedAt)
{
    public static RecordingResult From(Recording recording) => new(
        recording.Id, recording.SongId, recording.DisplayName,
        PartialDateResult.From(recording.RecordingDate),
        recording.RecordingLocation,
        recording.Status.ToStorageValue(), recording.IsDeleted,
        recording.CreatedAt, recording.UpdatedAt,
        recording.FirstPublishedAt, recording.PublishedAt);
}

public sealed record RecordingArtistResult(
    Guid Id, Guid RecordingId, Guid ArtistId, string ArtistName,
    int? DisplayPosition, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    string? ArtistStatus = null);

public sealed record RecordingVersionResult(
    Guid Id, Guid RecordingId, string Name, string Kind, bool IsDefault,
    bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static RecordingVersionResult From(RecordingVersion version) => new(
        version.Id, version.RecordingId, version.Name, version.Kind,
        version.IsDefault, version.IsDeleted, version.CreatedAt, version.UpdatedAt);
}

public sealed record ReleaseFormatResult(
    Guid Id, string Code, string Name, int DisplayOrder, bool IsActive,
    bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static ReleaseFormatResult From(ReleaseFormat format) => new(
        format.Id, format.Code, format.Name, format.DisplayOrder, format.IsActive,
        format.IsDeleted, format.CreatedAt, format.UpdatedAt);
}

public sealed record ReleaseResult(
    Guid Id, string? EditionName, PartialDateResult? ReleaseDate,
    string? CountryCode, string? RecordLabel, string? CatalogNumber,
    string? Barcode, string Status, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? FirstPublishedAt, DateTimeOffset? PublishedAt)
{
    public static ReleaseResult From(Release release) => new(
        release.Id, release.EditionName, PartialDateResult.From(release.ReleaseDate),
        release.CountryCode, release.RecordLabel, release.CatalogNumber,
        release.Barcode, release.Status.ToStorageValue(), release.IsDeleted,
        release.CreatedAt, release.UpdatedAt,
        release.FirstPublishedAt, release.PublishedAt);
}

public sealed record ReleaseTitleResult(
    Guid Id, Guid ReleaseId, Guid TitleId, string TitleName,
    int? DisplayPosition, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    string? TitleStatus = null);

public sealed record ReleaseMediumResult(
    Guid Id, Guid ReleaseId, Guid ReleaseFormatId, string ReleaseFormatCode,
    int Position, string? Identifier, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record TrackArtistResult(
    Guid Id, Guid TrackId, Guid ArtistId, string ArtistName,
    int? DisplayPosition, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    string? ArtistStatus = null);

public sealed record TrackResult(
    Guid Id, Guid ReleaseMediumId, Guid ReleaseId, Guid TitleId,
    Guid RecordingVersionId, Guid RecordingId, Guid SongId, int Position,
    IReadOnlyList<TrackArtistResult> Artists, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    string? RecordingStatus = null);

public sealed record CreateRecordingCommand(
    ActorContext Actor, Guid SongId, string? DisplayName,
    IReadOnlyList<Guid>? ArtistIds = null,
    PartialDateInput? RecordingDate = null, string? RecordingLocation = null);
public sealed record RenameRecordingCommand(
    ActorContext Actor, Guid RecordingId, string? DisplayName);
public sealed record UpdateRecordingDetailsCommand(
    ActorContext Actor, Guid RecordingId,
    PartialDateInput? RecordingDate, string? RecordingLocation);
public sealed record PublishRecordingCommand(ActorContext Actor, Guid RecordingId);
public sealed record ArchiveRecordingCommand(ActorContext Actor, Guid RecordingId);
public sealed record RepublishRecordingCommand(ActorContext Actor, Guid RecordingId);
public sealed record SoftDeleteRecordingCommand(ActorContext Actor, Guid RecordingId);
public sealed record RestoreRecordingCommand(ActorContext Actor, Guid RecordingId);
public sealed record AddRecordingArtistCommand(
    ActorContext Actor, Guid RecordingId, Guid ArtistId, int? DisplayPosition = null);
public sealed record RemoveRecordingArtistCommand(
    ActorContext Actor, Guid RecordingId, Guid ArtistId);
public sealed record AddRecordingVersionCommand(
    ActorContext Actor, Guid RecordingId, string Name, string Kind,
    bool MakeDefault = false);
public sealed record UpdateRecordingVersionCommand(
    ActorContext Actor, Guid RecordingVersionId, string Name, string Kind);
public sealed record SetDefaultRecordingVersionCommand(
    ActorContext Actor, Guid RecordingVersionId);
public sealed record SoftDeleteRecordingVersionCommand(
    ActorContext Actor, Guid RecordingVersionId);
public sealed record RestoreRecordingVersionCommand(
    ActorContext Actor, Guid RecordingVersionId);
public sealed record AddRecordingCreditCommand(
    ActorContext Actor, Guid RecordingId, Guid PersonId, Guid RoleId,
    string? CreditedAs, string? CreditDetail, int? DisplayOrder);
public sealed record UpdateRecordingCreditCommand(
    ActorContext Actor, Guid RecordingCreditId,
    string? CreditedAs, string? CreditDetail, int? DisplayOrder);
public sealed record SoftDeleteRecordingCreditCommand(
    ActorContext Actor, Guid RecordingCreditId);
public sealed record RestoreRecordingCreditCommand(
    ActorContext Actor, Guid RecordingCreditId);
public sealed record GetRecordingQuery(ActorContext? Actor, Guid RecordingId);
public sealed record ListRecordingsBySongQuery(ActorContext? Actor, Guid SongId);
public sealed record ListRecordingArtistsQuery(ActorContext? Actor, Guid RecordingId);
public sealed record ListRecordingVersionsQuery(ActorContext? Actor, Guid RecordingId);
public sealed record ListRecordingCreditsQuery(ActorContext? Actor, Guid RecordingId);

public sealed record CreateReleaseFormatCommand(
    ActorContext Actor, string Code, string Name, int DisplayOrder);
public sealed record RenameReleaseFormatCommand(
    ActorContext Actor, Guid ReleaseFormatId, string Name);
public sealed record SetReleaseFormatDisplayOrderCommand(
    ActorContext Actor, Guid ReleaseFormatId, int DisplayOrder);
public sealed record ActivateReleaseFormatCommand(
    ActorContext Actor, Guid ReleaseFormatId);
public sealed record DeactivateReleaseFormatCommand(
    ActorContext Actor, Guid ReleaseFormatId);
public sealed record SoftDeleteReleaseFormatCommand(
    ActorContext Actor, Guid ReleaseFormatId);
public sealed record RestoreReleaseFormatCommand(
    ActorContext Actor, Guid ReleaseFormatId);
public sealed record ListReleaseFormatsQuery(
    ActorContext? Actor, bool IncludeDeleted = false);

public sealed record CreateReleaseCommand(
    ActorContext Actor, string? EditionName, PartialDateInput? ReleaseDate,
    string? CountryCode, IReadOnlyList<Guid>? TitleIds = null,
    string? RecordLabel = null, string? CatalogNumber = null,
    string? Barcode = null);
public sealed record UpdateReleaseCommand(
    ActorContext Actor, Guid ReleaseId, string? EditionName,
    PartialDateInput? ReleaseDate, string? CountryCode,
    string? RecordLabel = null, string? CatalogNumber = null,
    string? Barcode = null);
public sealed record PublishReleaseCommand(ActorContext Actor, Guid ReleaseId);
public sealed record ArchiveReleaseCommand(ActorContext Actor, Guid ReleaseId);
public sealed record RepublishReleaseCommand(ActorContext Actor, Guid ReleaseId);
public sealed record SoftDeleteReleaseCommand(ActorContext Actor, Guid ReleaseId);
public sealed record RestoreReleaseCommand(ActorContext Actor, Guid ReleaseId);
public sealed record AddReleaseTitleCommand(
    ActorContext Actor, Guid ReleaseId, Guid TitleId, int? DisplayPosition = null);
public sealed record RemoveReleaseTitleCommand(
    ActorContext Actor, Guid ReleaseId, Guid TitleId);
public sealed record AddReleaseMediumCommand(
    ActorContext Actor, Guid ReleaseId, Guid ReleaseFormatId, int Position,
    string? Identifier = null);
public sealed record UpdateReleaseMediumCommand(
    ActorContext Actor, Guid ReleaseMediumId, Guid ReleaseFormatId, int Position,
    string? Identifier = null);
public sealed record SoftDeleteReleaseMediumCommand(
    ActorContext Actor, Guid ReleaseMediumId);
public sealed record RestoreReleaseMediumCommand(
    ActorContext Actor, Guid ReleaseMediumId);
public sealed record AddTrackCommand(
    ActorContext Actor, Guid ReleaseMediumId, Guid TitleId,
    Guid RecordingVersionId, int Position,
    IReadOnlyList<Guid>? ArtistIds = null);
public sealed record UpdateTrackCommand(
    ActorContext Actor, Guid TrackId, Guid TitleId, Guid RecordingVersionId,
    int Position);
public sealed record SoftDeleteTrackCommand(ActorContext Actor, Guid TrackId);
public sealed record RestoreTrackCommand(ActorContext Actor, Guid TrackId);
public sealed record AddTrackArtistCommand(
    ActorContext Actor, Guid TrackId, Guid ArtistId, int? DisplayPosition = null);
public sealed record RemoveTrackArtistCommand(
    ActorContext Actor, Guid TrackId, Guid ArtistId);
public sealed record GetReleaseQuery(ActorContext? Actor, Guid ReleaseId);
public sealed record SearchReleasesQuery(
    ActorContext? Actor, string? SearchTerm, int Page, int PageSize);
public sealed record SearchReleasesResult(
    IReadOnlyList<ReleaseResult> Items, int Page, int PageSize, int TotalCount);
public sealed record ListReleaseTitlesQuery(ActorContext? Actor, Guid ReleaseId);
public sealed record ListReleaseMediaQuery(ActorContext? Actor, Guid ReleaseId);
public sealed record ListTracksQuery(ActorContext? Actor, Guid ReleaseMediumId);

public interface IRecordingStore
{
    Task<Recording?> FindByIdAsync(
        Guid recordingId, bool includeDeleted, CancellationToken cancellationToken);
    void Add(Recording recording);
    Task<IReadOnlyList<Recording>> ListBySongAsync(
        Guid songId, bool includeUnpublished, CancellationToken cancellationToken);
    Task<RecordingArtist?> FindArtistAsync(
        Guid recordingId, Guid artistId, CancellationToken cancellationToken);
    void AddArtist(RecordingArtist recordingArtist);
    void RemoveArtist(RecordingArtist recordingArtist);
    Task<IReadOnlyList<RecordingArtist>> ListArtistsAsync(
        Guid recordingId, CancellationToken cancellationToken);
    Task<RecordingVersion?> FindVersionByIdAsync(
        Guid versionId, bool includeDeleted, CancellationToken cancellationToken);
    void AddVersion(RecordingVersion version);
    Task<IReadOnlyList<RecordingVersion>> ListVersionsAsync(
        Guid recordingId, bool includeDeleted, CancellationToken cancellationToken);
    Task<RecordingCredit?> FindCreditByIdAsync(
        Guid creditId, bool includeDeleted, CancellationToken cancellationToken);
    void AddCredit(RecordingCredit credit);
    Task<IReadOnlyList<RecordingCredit>> ListCreditsAsync(
        Guid recordingId, CancellationToken cancellationToken);
}

public interface IReleaseStore
{
    Task<Release?> FindByIdAsync(
        Guid releaseId, bool includeDeleted, CancellationToken cancellationToken);
    void Add(Release release);
    Task<(IReadOnlyList<Release> Items, int TotalCount)> SearchAsync(
        string? searchTerm, bool includeUnpublished, int page, int pageSize,
        CancellationToken cancellationToken);
    Task<ReleaseTitle?> FindTitleAsync(
        Guid releaseId, Guid titleId, CancellationToken cancellationToken);
    void AddTitle(ReleaseTitle releaseTitle);
    void RemoveTitle(ReleaseTitle releaseTitle);
    Task<IReadOnlyList<ReleaseTitle>> ListTitlesAsync(
        Guid releaseId, CancellationToken cancellationToken);
    Task<ReleaseFormat?> FindFormatByIdAsync(
        Guid formatId, bool includeDeleted, CancellationToken cancellationToken);
    Task<ReleaseFormat?> FindLiveFormatByCodeAsync(
        string code, CancellationToken cancellationToken);
    void AddFormat(ReleaseFormat format);
    Task<IReadOnlyList<ReleaseFormat>> ListFormatsAsync(
        bool includeInactive, CancellationToken cancellationToken, bool includeDeleted = false);
    Task<ReleaseMedium?> FindMediumByIdAsync(
        Guid mediumId, bool includeDeleted, CancellationToken cancellationToken);
    void AddMedium(ReleaseMedium medium);
    Task<IReadOnlyList<ReleaseMedium>> ListMediaAsync(
        Guid releaseId, bool includeDeleted, CancellationToken cancellationToken);
    Task<Track?> FindTrackByIdAsync(
        Guid trackId, bool includeDeleted, CancellationToken cancellationToken);
    void AddTrack(Track track);
    Task<IReadOnlyList<Track>> ListTracksByMediumAsync(
        Guid mediumId, bool includeDeleted, CancellationToken cancellationToken);
    Task<IReadOnlyList<Track>> ListTracksByReleaseAsync(
        Guid releaseId, CancellationToken cancellationToken);
    Task<TrackArtist?> FindTrackArtistAsync(
        Guid trackId, Guid artistId, CancellationToken cancellationToken);
    void AddTrackArtist(TrackArtist trackArtist);
    void RemoveTrackArtist(TrackArtist trackArtist);
    Task<IReadOnlyList<TrackArtist>> ListTrackArtistsAsync(
        IReadOnlyCollection<Guid> trackIds, CancellationToken cancellationToken);
}

internal static class ReleaseRecordingSnapshot
{
    public static string Serialize(Recording recording) => JsonSerializer.Serialize(new
    {
        id = recording.Id, songId = recording.SongId,
        displayName = recording.DisplayName,
        recordingDate = recording.RecordingDate?.Value,
        recordingDatePrecision = recording.RecordingDate?.PrecisionStorageValue,
        recordingLocation = recording.RecordingLocation,
        status = recording.Status.ToStorageValue(), isDeleted = recording.IsDeleted,
        createdAt = recording.CreatedAt, updatedAt = recording.UpdatedAt,
        firstPublishedAt = recording.FirstPublishedAt,
        publishedAt = recording.PublishedAt,
    });

    public static string Serialize(RecordingArtist artist) => JsonSerializer.Serialize(new
    {
        id = artist.Id, recordingId = artist.RecordingId, artistId = artist.ArtistId,
        displayPosition = artist.DisplayPosition,
        createdAt = artist.CreatedAt, updatedAt = artist.UpdatedAt,
    });

    public static string Serialize(RecordingVersion version) => JsonSerializer.Serialize(new
    {
        id = version.Id, recordingId = version.RecordingId, name = version.Name,
        kind = version.Kind, isDefault = version.IsDefault,
        isDeleted = version.IsDeleted,
        createdAt = version.CreatedAt, updatedAt = version.UpdatedAt,
    });

    public static string Serialize(RecordingCredit credit) => JsonSerializer.Serialize(new
    {
        id = credit.Id, recordingId = credit.RecordingId, personId = credit.PersonId,
        roleId = credit.RoleId, creditedAs = credit.CreditedAs,
        creditDetail = credit.CreditDetail, displayOrder = credit.DisplayOrder,
        isDeleted = credit.IsDeleted,
        createdAt = credit.CreatedAt, updatedAt = credit.UpdatedAt,
    });

    public static string Serialize(ReleaseFormat format) => JsonSerializer.Serialize(new
    {
        id = format.Id, code = format.Code, name = format.Name,
        displayOrder = format.DisplayOrder, isActive = format.IsActive,
        isDeleted = format.IsDeleted,
        createdAt = format.CreatedAt, updatedAt = format.UpdatedAt,
    });

    public static string Serialize(Release release) => JsonSerializer.Serialize(new
    {
        id = release.Id, editionName = release.EditionName,
        releaseDate = release.ReleaseDate?.Value,
        releaseDatePrecision = release.ReleaseDate?.PrecisionStorageValue,
        countryCode = release.CountryCode,
        recordLabel = release.RecordLabel,
        catalogNumber = release.CatalogNumber, barcode = release.Barcode,
        status = release.Status.ToStorageValue(), isDeleted = release.IsDeleted,
        createdAt = release.CreatedAt, updatedAt = release.UpdatedAt,
        firstPublishedAt = release.FirstPublishedAt, publishedAt = release.PublishedAt,
    });

    public static string Serialize(ReleaseTitle title) => JsonSerializer.Serialize(new
    {
        id = title.Id, releaseId = title.ReleaseId, titleId = title.TitleId,
        displayPosition = title.DisplayPosition,
        createdAt = title.CreatedAt, updatedAt = title.UpdatedAt,
    });

    public static string Serialize(ReleaseMedium medium) => JsonSerializer.Serialize(new
    {
        id = medium.Id, releaseId = medium.ReleaseId,
        releaseFormatId = medium.ReleaseFormatId, position = medium.Position,
        identifier = medium.Identifier, isDeleted = medium.IsDeleted,
        createdAt = medium.CreatedAt, updatedAt = medium.UpdatedAt,
    });

    public static string Serialize(Track track) => JsonSerializer.Serialize(new
    {
        id = track.Id, releaseMediumId = track.ReleaseMediumId,
        releaseId = track.ReleaseId, titleId = track.TitleId,
        recordingVersionId = track.RecordingVersionId, position = track.Position,
        isDeleted = track.IsDeleted,
        createdAt = track.CreatedAt, updatedAt = track.UpdatedAt,
    });

    public static string Serialize(TrackArtist artist) => JsonSerializer.Serialize(new
    {
        id = artist.Id, trackId = artist.TrackId, artistId = artist.ArtistId,
        displayPosition = artist.DisplayPosition,
        createdAt = artist.CreatedAt, updatedAt = artist.UpdatedAt,
    });

    public static string Removed(Guid id) =>
        JsonSerializer.Serialize(new { id, removed = true });
}

/// <summary>
/// Recording write use cases: exactly one default version (P1-B), at
/// least one Artist before publication (Q11), and performance credits in
/// the recording_credit role context, never copied from SongCredit.
/// </summary>
public sealed class RecordingCommandHandlers(
    IRecordingStore recordingStore,
    ISongStore songStore,
    IArtistStore artistStore,
    IPersonStore personStore,
    IRoleStore roleStore,
    ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private const string ForbiddenMessage =
        "Only an Admin can change catalog records.";

    public async Task<UseCaseResult<RecordingResult>> HandleAsync(
        CreateRecordingCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<RecordingResult>.Forbidden(ForbiddenMessage);
        }

        var song = await songStore.FindByIdAsync(
            command.SongId, includeDeleted: false, cancellationToken);
        if (song is null)
        {
            return UseCaseResult<RecordingResult>.NotFound("Song not found.");
        }

        var artistIds = (command.ArtistIds ?? []).Distinct().ToList();
        foreach (var artistId in artistIds)
        {
            var artist = await artistStore.FindByIdAsync(
                artistId, includeDeleted: false, cancellationToken);
            if (artist is null)
            {
                return UseCaseResult<RecordingResult>.NotFound("Artist not found.");
            }
        }

        var now = timeProvider.GetUtcNow();
        Recording recording;
        try
        {
            recording = Recording.Create(
                command.SongId, command.DisplayName, now,
                command.RecordingDate?.ToPartialDate(), command.RecordingLocation);
        }
        catch (DomainException exception)
        {
            return UseCaseResult<RecordingResult>.ValidationFailed(exception.Message);
        }

        recordingStore.Add(recording);
        // P1-B: a Recording is always created together with its default
        // version, in the same transaction.
        recordingStore.AddVersion(RecordingVersion.CreateDefault(recording.Id, now));
        var position = 1;
        foreach (var artistId in artistIds)
        {
            recordingStore.AddArtist(
                RecordingArtist.Create(recording.Id, artistId, position++, now));
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(Recording), recording.Id,
            "create", beforeJson: null, ReleaseRecordingSnapshot.Serialize(recording),
            () => RecordingResult.From(recording), cancellationToken);
    }

    public Task<UseCaseResult<RecordingResult>> HandleAsync(
        RenameRecordingCommand command, CancellationToken cancellationToken) =>
        ExecuteRecordingAsync(command.Actor, command.RecordingId, "rename",
            (recording, now) => recording.Rename(command.DisplayName, now),
            cancellationToken);

    public Task<UseCaseResult<RecordingResult>> HandleAsync(
        UpdateRecordingDetailsCommand command, CancellationToken cancellationToken) =>
        ExecuteRecordingAsync(command.Actor, command.RecordingId, "update_details",
            (recording, now) => recording.UpdateDescriptiveFields(
                command.RecordingDate?.ToPartialDate(),
                command.RecordingLocation, now),
            cancellationToken);

    public async Task<UseCaseResult<RecordingResult>> HandleAsync(
        PublishRecordingCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<RecordingResult>.Forbidden(ForbiddenMessage);
        }

        var artists = await recordingStore.ListArtistsAsync(
            command.RecordingId, cancellationToken);
        if (artists.Count == 0)
        {
            // Q11: the Draft-only exception ends at publication.
            return UseCaseResult<RecordingResult>.ValidationFailed(
                "A recording requires at least one artist before publication.");
        }

        return await ExecuteRecordingAsync(command.Actor, command.RecordingId,
            "publish", (recording, now) => recording.Publish(now), cancellationToken);
    }

    public Task<UseCaseResult<RecordingResult>> HandleAsync(
        ArchiveRecordingCommand command, CancellationToken cancellationToken) =>
        ExecuteRecordingAsync(command.Actor, command.RecordingId, "archive",
            (recording, now) => recording.Archive(now), cancellationToken);

    public async Task<UseCaseResult<RecordingResult>> HandleAsync(
        RepublishRecordingCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<RecordingResult>.Forbidden(ForbiddenMessage);
        }

        var artists = await recordingStore.ListArtistsAsync(
            command.RecordingId, cancellationToken);
        if (artists.Count == 0)
        {
            return UseCaseResult<RecordingResult>.ValidationFailed(
                "A recording requires at least one artist before publication.");
        }

        return await ExecuteRecordingAsync(command.Actor, command.RecordingId,
            "republish", (recording, now) => recording.Republish(now),
            cancellationToken);
    }

    public Task<UseCaseResult<RecordingResult>> HandleAsync(
        SoftDeleteRecordingCommand command, CancellationToken cancellationToken) =>
        ExecuteRecordingAsync(command.Actor, command.RecordingId, "soft_delete",
            (recording, now) => recording.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<RecordingResult>> HandleAsync(
        RestoreRecordingCommand command, CancellationToken cancellationToken) =>
        ExecuteRecordingAsync(command.Actor, command.RecordingId, "restore",
            (recording, now) => recording.Restore(now), cancellationToken);

    public async Task<UseCaseResult<RecordingArtistResult>> HandleAsync(
        AddRecordingArtistCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<RecordingArtistResult>.Forbidden(ForbiddenMessage);
        }

        var recording = await recordingStore.FindByIdAsync(
            command.RecordingId, includeDeleted: false, cancellationToken);
        if (recording is null)
        {
            return UseCaseResult<RecordingArtistResult>.NotFound(
                "Recording not found.");
        }

        var artist = await artistStore.FindByIdAsync(
            command.ArtistId, includeDeleted: false, cancellationToken);
        if (artist is null)
        {
            return UseCaseResult<RecordingArtistResult>.NotFound("Artist not found.");
        }

        var existing = await recordingStore.FindArtistAsync(
            command.RecordingId, command.ArtistId, cancellationToken);
        if (existing is not null)
        {
            return UseCaseResult<RecordingArtistResult>.Conflict(
                "The artist is already associated with this recording.");
        }

        RecordingArtist recordingArtist;
        try
        {
            recordingArtist = RecordingArtist.Create(
                command.RecordingId, command.ArtistId, command.DisplayPosition,
                timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<RecordingArtistResult>.ValidationFailed(
                exception.Message);
        }

        recordingStore.AddArtist(recordingArtist);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(),
            nameof(RecordingArtist), recordingArtist.Id, "create", beforeJson: null,
            ReleaseRecordingSnapshot.Serialize(recordingArtist),
            () => ToResult(recordingArtist, artist), cancellationToken);
    }

    public async Task<UseCaseResult<RecordingArtistResult>> HandleAsync(
        RemoveRecordingArtistCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<RecordingArtistResult>.Forbidden(ForbiddenMessage);
        }

        var recording = await recordingStore.FindByIdAsync(
            command.RecordingId, includeDeleted: false, cancellationToken);
        if (recording is null)
        {
            return UseCaseResult<RecordingArtistResult>.NotFound(
                "Recording not found.");
        }

        var existing = await recordingStore.FindArtistAsync(
            command.RecordingId, command.ArtistId, cancellationToken);
        if (existing is null)
        {
            return UseCaseResult<RecordingArtistResult>.NotFound(
                "Recording artist not found.");
        }

        // Q11 keeps holding while Published: the last Artist cannot be
        // removed from a published Recording.
        if (recording.Status == CatalogStatus.Published)
        {
            var artists = await recordingStore.ListArtistsAsync(
                command.RecordingId, cancellationToken);
            if (artists.Count <= 1)
            {
                return UseCaseResult<RecordingArtistResult>.ValidationFailed(
                    "A published recording requires at least one artist.");
            }
        }

        var artist = await artistStore.FindByIdAsync(
            command.ArtistId, includeDeleted: true, cancellationToken);
        var beforeJson = ReleaseRecordingSnapshot.Serialize(existing);
        recordingStore.RemoveArtist(existing);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(),
            nameof(RecordingArtist), existing.Id, "remove", beforeJson,
            ReleaseRecordingSnapshot.Removed(existing.Id),
            () => ToResult(existing, artist), cancellationToken);
    }

    public async Task<UseCaseResult<RecordingVersionResult>> HandleAsync(
        AddRecordingVersionCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<RecordingVersionResult>.Forbidden(ForbiddenMessage);
        }

        var recording = await recordingStore.FindByIdAsync(
            command.RecordingId, includeDeleted: false, cancellationToken);
        if (recording is null)
        {
            return UseCaseResult<RecordingVersionResult>.NotFound(
                "Recording not found.");
        }

        var now = timeProvider.GetUtcNow();
        RecordingVersion version;
        try
        {
            version = RecordingVersion.Create(
                command.RecordingId, command.Name,
                RecordingVersionKindExtensions.ParseKind(command.Kind),
                command.MakeDefault, now);
        }
        catch (DomainException exception)
        {
            return UseCaseResult<RecordingVersionResult>.ValidationFailed(
                exception.Message);
        }

        if (command.MakeDefault)
        {
            await ClearCurrentDefaultAsync(command.RecordingId, now, cancellationToken);
        }

        recordingStore.AddVersion(version);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(RecordingVersion), version.Id,
            "create", beforeJson: null, ReleaseRecordingSnapshot.Serialize(version),
            () => RecordingVersionResult.From(version), cancellationToken);
    }

    public Task<UseCaseResult<RecordingVersionResult>> HandleAsync(
        UpdateRecordingVersionCommand command, CancellationToken cancellationToken) =>
        ExecuteVersionAsync(command.Actor, command.RecordingVersionId, "update",
            (version, now) => version.Rename(
                command.Name,
                RecordingVersionKindExtensions.ParseKind(command.Kind), now),
            cancellationToken);

    public async Task<UseCaseResult<RecordingVersionResult>> HandleAsync(
        SetDefaultRecordingVersionCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<RecordingVersionResult>.Forbidden(ForbiddenMessage);
        }

        var version = await recordingStore.FindVersionByIdAsync(
            command.RecordingVersionId, includeDeleted: false, cancellationToken);
        if (version is null)
        {
            return UseCaseResult<RecordingVersionResult>.NotFound(
                "Recording version not found.");
        }

        var now = timeProvider.GetUtcNow();
        var beforeJson = ReleaseRecordingSnapshot.Serialize(version);
        // Atomic default swap in one transaction (P1-B).
        await ClearCurrentDefaultAsync(version.RecordingId, now, cancellationToken);
        version.MarkDefault(now);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(RecordingVersion), version.Id,
            "set_default", beforeJson, ReleaseRecordingSnapshot.Serialize(version),
            () => RecordingVersionResult.From(version), cancellationToken);
    }

    public async Task<UseCaseResult<RecordingVersionResult>> HandleAsync(
        SoftDeleteRecordingVersionCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<RecordingVersionResult>.Forbidden(ForbiddenMessage);
        }

        var version = await recordingStore.FindVersionByIdAsync(
            command.RecordingVersionId, includeDeleted: true, cancellationToken);
        if (version is null)
        {
            return UseCaseResult<RecordingVersionResult>.NotFound(
                "Recording version not found.");
        }

        if (version.IsDefault && !version.IsDeleted)
        {
            // P1-B: never leave a Recording without a default; another
            // version must become default first.
            return UseCaseResult<RecordingVersionResult>.ValidationFailed(
                "The default recording version cannot be deleted; " +
                "set another version as default first.");
        }

        return await ExecuteVersionAsync(command.Actor, command.RecordingVersionId,
            "soft_delete", (target, now) => target.SoftDelete(now), cancellationToken);
    }

    public async Task<UseCaseResult<RecordingVersionResult>> HandleAsync(
        RestoreRecordingVersionCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<RecordingVersionResult>.Forbidden(ForbiddenMessage);
        }

        var version = await recordingStore.FindVersionByIdAsync(
            command.RecordingVersionId, includeDeleted: true, cancellationToken);
        if (version is null)
        {
            return UseCaseResult<RecordingVersionResult>.NotFound(
                "Recording version not found.");
        }

        if (version.IsDefault)
        {
            var versions = await recordingStore.ListVersionsAsync(
                version.RecordingId, includeDeleted: false, cancellationToken);
            if (versions.Any(other => other.IsDefault && other.Id != version.Id))
            {
                return UseCaseResult<RecordingVersionResult>.Conflict(
                    "Another version is already the default for this recording.");
            }
        }

        return await ExecuteVersionAsync(command.Actor, command.RecordingVersionId,
            "restore", (target, now) => target.Restore(now), cancellationToken);
    }

    public async Task<UseCaseResult<CreditResult>> HandleAsync(
        AddRecordingCreditCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<CreditResult>.Forbidden(ForbiddenMessage);
        }

        var recording = await recordingStore.FindByIdAsync(
            command.RecordingId, includeDeleted: false, cancellationToken);
        if (recording is null)
        {
            return UseCaseResult<CreditResult>.NotFound("Recording not found.");
        }

        var person = await personStore.FindByIdAsync(
            command.PersonId, includeDeleted: false, cancellationToken);
        if (person is null)
        {
            return UseCaseResult<CreditResult>.NotFound("Person not found.");
        }

        var role = await roleStore.FindByIdAsync(
            command.RoleId, includeDeleted: false, cancellationToken);
        if (role is null)
        {
            return UseCaseResult<CreditResult>.NotFound("Role not found.");
        }

        if (!role.IsActive)
        {
            return UseCaseResult<CreditResult>.ValidationFailed(
                "The role is inactive and cannot be assigned.");
        }

        var contexts = await roleStore.ListContextsAsync(
            command.RoleId, cancellationToken);
        if (!contexts.Any(context =>
                context.Context == RoleContextKind.RecordingCredit.ToStorageValue()))
        {
            return UseCaseResult<CreditResult>.ValidationFailed(
                $"The role '{role.CanonicalName}' is not applicable in the " +
                "'recording_credit' context.");
        }

        RecordingCredit credit;
        try
        {
            credit = RecordingCredit.Create(
                command.RecordingId, command.PersonId, command.RoleId,
                command.CreditedAs, command.CreditDetail, command.DisplayOrder,
                timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<CreditResult>.ValidationFailed(exception.Message);
        }

        var existing = await recordingStore.ListCreditsAsync(
            command.RecordingId, cancellationToken);
        if (existing.Any(other =>
                other.PersonId == credit.PersonId && other.RoleId == credit.RoleId &&
                other.NormalizedCreditDetail == credit.NormalizedCreditDetail))
        {
            return UseCaseResult<CreditResult>.Conflict(
                "An identical credit already exists for this recording, person, " +
                "role and detail.");
        }

        recordingStore.AddCredit(credit);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(),
            nameof(RecordingCredit), credit.Id, "create", beforeJson: null,
            ReleaseRecordingSnapshot.Serialize(credit),
            () => CreditCommandHandlers.ToCreditResult(
                credit, credit.RecordingId, person, role),
            cancellationToken);
    }

    public Task<UseCaseResult<CreditResult>> HandleAsync(
        UpdateRecordingCreditCommand command, CancellationToken cancellationToken) =>
        ExecuteCreditAsync(command.Actor, command.RecordingCreditId, "update",
            (credit, now) => credit.UpdateDetails(
                command.CreditedAs, command.CreditDetail, command.DisplayOrder, now),
            cancellationToken);

    public Task<UseCaseResult<CreditResult>> HandleAsync(
        SoftDeleteRecordingCreditCommand command, CancellationToken cancellationToken) =>
        ExecuteCreditAsync(command.Actor, command.RecordingCreditId, "soft_delete",
            (credit, now) => credit.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<CreditResult>> HandleAsync(
        RestoreRecordingCreditCommand command, CancellationToken cancellationToken) =>
        ExecuteCreditAsync(command.Actor, command.RecordingCreditId, "restore",
            (credit, now) => credit.Restore(now), cancellationToken);

    internal static RecordingArtistResult ToResult(
        RecordingArtist recordingArtist, Artist? artist) => new(
        recordingArtist.Id, recordingArtist.RecordingId, recordingArtist.ArtistId,
        artist?.Name ?? string.Empty, recordingArtist.DisplayPosition,
        recordingArtist.CreatedAt, recordingArtist.UpdatedAt,
        artist?.Status.ToStorageValue());

    private async Task ClearCurrentDefaultAsync(
        Guid recordingId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var versions = await recordingStore.ListVersionsAsync(
            recordingId, includeDeleted: false, cancellationToken);
        foreach (var current in versions.Where(version => version.IsDefault))
        {
            current.ClearDefault(now);
        }
    }

    private async Task<UseCaseResult<RecordingResult>> ExecuteRecordingAsync(
        ActorContext actor, Guid recordingId, string operation,
        Action<Recording, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Recording),
                recordingId, operation, "Forbidden: Admin required.",
                cancellationToken);
            return UseCaseResult<RecordingResult>.Forbidden(ForbiddenMessage);
        }

        var recording = await recordingStore.FindByIdAsync(
            recordingId, includeDeleted: true, cancellationToken);
        if (recording is null)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Recording),
                recordingId, operation, "Recording not found.", cancellationToken);
            return UseCaseResult<RecordingResult>.NotFound("Recording not found.");
        }

        var beforeJson = ReleaseRecordingSnapshot.Serialize(recording);
        try
        {
            mutate(recording, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Recording),
                recordingId, operation, exception.Message, cancellationToken);
            return UseCaseResult<RecordingResult>.ValidationFailed(exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Recording),
            recording.Id, operation, beforeJson,
            ReleaseRecordingSnapshot.Serialize(recording),
            () => RecordingResult.From(recording), cancellationToken);
    }

    private async Task<UseCaseResult<RecordingVersionResult>> ExecuteVersionAsync(
        ActorContext actor, Guid versionId, string operation,
        Action<RecordingVersion, DateTimeOffset> mutate,
        CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(RecordingVersion),
                versionId, operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<RecordingVersionResult>.Forbidden(ForbiddenMessage);
        }

        var version = await recordingStore.FindVersionByIdAsync(
            versionId, includeDeleted: true, cancellationToken);
        if (version is null)
        {
            return UseCaseResult<RecordingVersionResult>.NotFound(
                "Recording version not found.");
        }

        var beforeJson = ReleaseRecordingSnapshot.Serialize(version);
        try
        {
            mutate(version, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(RecordingVersion),
                versionId, operation, exception.Message, cancellationToken);
            return UseCaseResult<RecordingVersionResult>.ValidationFailed(
                exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(RecordingVersion),
            version.Id, operation, beforeJson,
            ReleaseRecordingSnapshot.Serialize(version),
            () => RecordingVersionResult.From(version), cancellationToken);
    }

    private async Task<UseCaseResult<CreditResult>> ExecuteCreditAsync(
        ActorContext actor, Guid creditId, string operation,
        Action<RecordingCredit, DateTimeOffset> mutate,
        CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(RecordingCredit),
                creditId, operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<CreditResult>.Forbidden(ForbiddenMessage);
        }

        var credit = await recordingStore.FindCreditByIdAsync(
            creditId, includeDeleted: true, cancellationToken);
        if (credit is null)
        {
            return UseCaseResult<CreditResult>.NotFound("Recording credit not found.");
        }

        if (operation == "restore")
        {
            var existing = await recordingStore.ListCreditsAsync(
                credit.RecordingId, cancellationToken);
            if (existing.Any(other =>
                    other.Id != credit.Id && other.PersonId == credit.PersonId &&
                    other.RoleId == credit.RoleId &&
                    other.NormalizedCreditDetail == credit.NormalizedCreditDetail))
            {
                return UseCaseResult<CreditResult>.Conflict(
                    "An identical live credit already exists for this recording, " +
                    "person, role and detail.");
            }
        }

        var person = await personStore.FindByIdAsync(
            credit.PersonId, includeDeleted: true, cancellationToken);
        var role = await roleStore.FindByIdAsync(
            credit.RoleId, includeDeleted: true, cancellationToken);
        var beforeJson = ReleaseRecordingSnapshot.Serialize(credit);
        try
        {
            mutate(credit, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(RecordingCredit),
                creditId, operation, exception.Message, cancellationToken);
            return UseCaseResult<CreditResult>.ValidationFailed(exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(RecordingCredit),
            credit.Id, operation, beforeJson,
            ReleaseRecordingSnapshot.Serialize(credit),
            () => CreditCommandHandlers.ToCreditResult(
                credit, credit.RecordingId, person, role),
            cancellationToken);
    }
}

public sealed class RecordingQueryHandlers(
    IRecordingStore recordingStore,
    ISongStore songStore,
    IArtistStore artistStore,
    IPersonStore personStore,
    IRoleStore roleStore)
{
    public async Task<UseCaseResult<RecordingResult>> HandleAsync(
        GetRecordingQuery query, CancellationToken cancellationToken)
    {
        var recording = await FindVisibleAsync(
            query.Actor, query.RecordingId, cancellationToken);
        return recording is null
            ? UseCaseResult<RecordingResult>.NotFound("Recording not found.")
            : UseCaseResult<RecordingResult>.Success(RecordingResult.From(recording));
    }

    public async Task<UseCaseResult<IReadOnlyList<RecordingResult>>> HandleAsync(
        ListRecordingsBySongQuery query, CancellationToken cancellationToken)
    {
        var isAdmin = query.Actor?.IsAdmin == true;
        var song = await songStore.FindByIdAsync(
            query.SongId, includeDeleted: false, cancellationToken);
        if (song is null || (!isAdmin && song.Status != CatalogStatus.Published))
        {
            return UseCaseResult<IReadOnlyList<RecordingResult>>.NotFound(
                "Song not found.");
        }

        var recordings = await recordingStore.ListBySongAsync(
            query.SongId, includeUnpublished: isAdmin, cancellationToken);
        return UseCaseResult<IReadOnlyList<RecordingResult>>.Success(
            recordings.Select(RecordingResult.From).ToList());
    }

    public async Task<UseCaseResult<IReadOnlyList<RecordingArtistResult>>> HandleAsync(
        ListRecordingArtistsQuery query, CancellationToken cancellationToken)
    {
        var isAdmin = query.Actor?.IsAdmin == true;
        var recording = await FindVisibleAsync(
            query.Actor, query.RecordingId, cancellationToken);
        if (recording is null)
        {
            return UseCaseResult<IReadOnlyList<RecordingArtistResult>>.NotFound(
                "Recording not found.");
        }

        var associations = await recordingStore.ListArtistsAsync(
            query.RecordingId, cancellationToken);
        var results = new List<RecordingArtistResult>();
        foreach (var association in associations)
        {
            var artist = await artistStore.FindByIdAsync(
                association.ArtistId, includeDeleted: false, cancellationToken);
            if (artist is null ||
                (!isAdmin && artist.Status != CatalogStatus.Published))
            {
                continue;
            }

            results.Add(RecordingCommandHandlers.ToResult(association, artist));
        }

        return UseCaseResult<IReadOnlyList<RecordingArtistResult>>.Success(results);
    }

    public async Task<UseCaseResult<IReadOnlyList<RecordingVersionResult>>> HandleAsync(
        ListRecordingVersionsQuery query, CancellationToken cancellationToken)
    {
        var recording = await FindVisibleAsync(
            query.Actor, query.RecordingId, cancellationToken);
        if (recording is null)
        {
            return UseCaseResult<IReadOnlyList<RecordingVersionResult>>.NotFound(
                "Recording not found.");
        }

        var versions = await recordingStore.ListVersionsAsync(
            query.RecordingId, includeDeleted: false, cancellationToken);
        return UseCaseResult<IReadOnlyList<RecordingVersionResult>>.Success(
            versions.Select(RecordingVersionResult.From).ToList());
    }

    public async Task<UseCaseResult<IReadOnlyList<CreditResult>>> HandleAsync(
        ListRecordingCreditsQuery query, CancellationToken cancellationToken)
    {
        var isAdmin = query.Actor?.IsAdmin == true;
        var recording = await FindVisibleAsync(
            query.Actor, query.RecordingId, cancellationToken);
        if (recording is null)
        {
            return UseCaseResult<IReadOnlyList<CreditResult>>.NotFound(
                "Recording not found.");
        }

        var credits = await recordingStore.ListCreditsAsync(
            query.RecordingId, cancellationToken);
        var results = new List<CreditResult>();
        foreach (var credit in credits)
        {
            var person = await personStore.FindByIdAsync(
                credit.PersonId, includeDeleted: false, cancellationToken);
            if (person is null ||
                (!isAdmin && person.Status != CatalogStatus.Published))
            {
                continue;
            }

            var role = await roleStore.FindByIdAsync(
                credit.RoleId, includeDeleted: true, cancellationToken);
            results.Add(CreditCommandHandlers.ToCreditResult(
                credit, credit.RecordingId, person, role));
        }

        return UseCaseResult<IReadOnlyList<CreditResult>>.Success(results);
    }

    private async Task<Recording?> FindVisibleAsync(
        ActorContext? actor, Guid recordingId, CancellationToken cancellationToken)
    {
        var recording = await recordingStore.FindByIdAsync(
            recordingId, includeDeleted: false, cancellationToken);
        if (recording is null ||
            (actor?.IsAdmin != true && recording.Status != CatalogStatus.Published))
        {
            return null;
        }

        return recording;
    }
}

/// <summary>
/// Release write use cases: multi-Title editions with ordered media and
/// the ReleaseMedium to Track tracklist. Publishing requires at least
/// one Title and at least one Artist on every live Track (Q11); zero
/// Titles are allowed while a Draft is being identified.
/// </summary>
public sealed class ReleaseCommandHandlers(
    IReleaseStore releaseStore,
    IRecordingStore recordingStore,
    ITitleStore titleStore,
    IArtistStore artistStore,
    ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private const string ForbiddenMessage =
        "Only an Admin can change catalog records.";

    public async Task<UseCaseResult<ReleaseFormatResult>> HandleAsync(
        CreateReleaseFormatCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<ReleaseFormatResult>.Forbidden(ForbiddenMessage);
        }

        ReleaseFormat format;
        try
        {
            format = ReleaseFormat.Create(
                command.Code, command.Name, command.DisplayOrder,
                timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<ReleaseFormatResult>.ValidationFailed(
                exception.Message);
        }

        var conflict = await releaseStore.FindLiveFormatByCodeAsync(
            format.Code, cancellationToken);
        if (conflict is not null)
        {
            return UseCaseResult<ReleaseFormatResult>.Conflict(
                "A live release format with the same code already exists.");
        }

        releaseStore.AddFormat(format);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(),
            nameof(ReleaseFormat), format.Id, "create", beforeJson: null,
            ReleaseRecordingSnapshot.Serialize(format),
            () => ReleaseFormatResult.From(format), cancellationToken);
    }

    public Task<UseCaseResult<ReleaseFormatResult>> HandleAsync(
        RenameReleaseFormatCommand command, CancellationToken cancellationToken) =>
        ExecuteFormatAsync(command.Actor, command.ReleaseFormatId, "rename",
            (format, now) => format.Rename(command.Name, now), cancellationToken);

    public Task<UseCaseResult<ReleaseFormatResult>> HandleAsync(
        SetReleaseFormatDisplayOrderCommand command,
        CancellationToken cancellationToken) =>
        ExecuteFormatAsync(command.Actor, command.ReleaseFormatId,
            "set_display_order",
            (format, now) => format.SetDisplayOrder(command.DisplayOrder, now),
            cancellationToken);

    public Task<UseCaseResult<ReleaseFormatResult>> HandleAsync(
        ActivateReleaseFormatCommand command, CancellationToken cancellationToken) =>
        ExecuteFormatAsync(command.Actor, command.ReleaseFormatId, "activate",
            (format, now) => format.Activate(now), cancellationToken);

    public Task<UseCaseResult<ReleaseFormatResult>> HandleAsync(
        DeactivateReleaseFormatCommand command, CancellationToken cancellationToken) =>
        ExecuteFormatAsync(command.Actor, command.ReleaseFormatId, "deactivate",
            (format, now) => format.Deactivate(now), cancellationToken);

    public Task<UseCaseResult<ReleaseFormatResult>> HandleAsync(
        SoftDeleteReleaseFormatCommand command, CancellationToken cancellationToken) =>
        ExecuteFormatAsync(command.Actor, command.ReleaseFormatId, "soft_delete",
            (format, now) => format.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<ReleaseFormatResult>> HandleAsync(
        RestoreReleaseFormatCommand command, CancellationToken cancellationToken) =>
        ExecuteFormatAsync(command.Actor, command.ReleaseFormatId, "restore",
            (format, now) => format.Restore(now), cancellationToken);

    public async Task<UseCaseResult<ReleaseResult>> HandleAsync(
        CreateReleaseCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<ReleaseResult>.Forbidden(ForbiddenMessage);
        }

        var titleIds = (command.TitleIds ?? []).Distinct().ToList();
        foreach (var titleId in titleIds)
        {
            var title = await titleStore.FindByIdAsync(
                titleId, includeDeleted: false, cancellationToken);
            if (title is null)
            {
                return UseCaseResult<ReleaseResult>.NotFound("Title not found.");
            }
        }

        var now = timeProvider.GetUtcNow();
        Release release;
        try
        {
            release = Release.Create(
                command.EditionName, command.ReleaseDate?.ToPartialDate(),
                command.CountryCode, now,
                command.RecordLabel, command.CatalogNumber, command.Barcode);
        }
        catch (DomainException exception)
        {
            return UseCaseResult<ReleaseResult>.ValidationFailed(exception.Message);
        }

        releaseStore.Add(release);
        var position = 1;
        foreach (var titleId in titleIds)
        {
            releaseStore.AddTitle(
                ReleaseTitle.Create(release.Id, titleId, position++, now));
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(Release), release.Id,
            "create", beforeJson: null, ReleaseRecordingSnapshot.Serialize(release),
            () => ReleaseResult.From(release), cancellationToken);
    }

    public Task<UseCaseResult<ReleaseResult>> HandleAsync(
        UpdateReleaseCommand command, CancellationToken cancellationToken) =>
        ExecuteReleaseAsync(command.Actor, command.ReleaseId, "update",
            (release, now) => release.UpdateDetails(
                command.EditionName, command.ReleaseDate?.ToPartialDate(),
                command.CountryCode, command.RecordLabel, command.CatalogNumber,
                command.Barcode, now),
            cancellationToken);

    public async Task<UseCaseResult<ReleaseResult>> HandleAsync(
        PublishReleaseCommand command, CancellationToken cancellationToken)
    {
        var error = await ValidatePublishableAsync(
            command.Actor, command.ReleaseId, cancellationToken);
        if (error is not null)
        {
            return error;
        }

        return await ExecuteReleaseAsync(command.Actor, command.ReleaseId,
            "publish", (release, now) => release.Publish(now), cancellationToken);
    }

    public Task<UseCaseResult<ReleaseResult>> HandleAsync(
        ArchiveReleaseCommand command, CancellationToken cancellationToken) =>
        ExecuteReleaseAsync(command.Actor, command.ReleaseId, "archive",
            (release, now) => release.Archive(now), cancellationToken);

    public async Task<UseCaseResult<ReleaseResult>> HandleAsync(
        RepublishReleaseCommand command, CancellationToken cancellationToken)
    {
        var error = await ValidatePublishableAsync(
            command.Actor, command.ReleaseId, cancellationToken);
        if (error is not null)
        {
            return error;
        }

        return await ExecuteReleaseAsync(command.Actor, command.ReleaseId,
            "republish", (release, now) => release.Republish(now), cancellationToken);
    }

    public Task<UseCaseResult<ReleaseResult>> HandleAsync(
        SoftDeleteReleaseCommand command, CancellationToken cancellationToken) =>
        ExecuteReleaseAsync(command.Actor, command.ReleaseId, "soft_delete",
            (release, now) => release.SoftDelete(now), cancellationToken);

    public Task<UseCaseResult<ReleaseResult>> HandleAsync(
        RestoreReleaseCommand command, CancellationToken cancellationToken) =>
        ExecuteReleaseAsync(command.Actor, command.ReleaseId, "restore",
            (release, now) => release.Restore(now), cancellationToken);

    public async Task<UseCaseResult<ReleaseTitleResult>> HandleAsync(
        AddReleaseTitleCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<ReleaseTitleResult>.Forbidden(ForbiddenMessage);
        }

        var release = await releaseStore.FindByIdAsync(
            command.ReleaseId, includeDeleted: false, cancellationToken);
        if (release is null)
        {
            return UseCaseResult<ReleaseTitleResult>.NotFound("Release not found.");
        }

        var title = await titleStore.FindByIdAsync(
            command.TitleId, includeDeleted: false, cancellationToken);
        if (title is null)
        {
            return UseCaseResult<ReleaseTitleResult>.NotFound("Title not found.");
        }

        var existing = await releaseStore.FindTitleAsync(
            command.ReleaseId, command.TitleId, cancellationToken);
        if (existing is not null)
        {
            return UseCaseResult<ReleaseTitleResult>.Conflict(
                "The title is already associated with this release.");
        }

        ReleaseTitle releaseTitle;
        try
        {
            releaseTitle = ReleaseTitle.Create(
                command.ReleaseId, command.TitleId, command.DisplayPosition,
                timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<ReleaseTitleResult>.ValidationFailed(
                exception.Message);
        }

        releaseStore.AddTitle(releaseTitle);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(),
            nameof(ReleaseTitle), releaseTitle.Id, "create", beforeJson: null,
            ReleaseRecordingSnapshot.Serialize(releaseTitle),
            () => ToResult(releaseTitle, title), cancellationToken);
    }

    public async Task<UseCaseResult<ReleaseTitleResult>> HandleAsync(
        RemoveReleaseTitleCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<ReleaseTitleResult>.Forbidden(ForbiddenMessage);
        }

        var existing = await releaseStore.FindTitleAsync(
            command.ReleaseId, command.TitleId, cancellationToken);
        if (existing is null)
        {
            return UseCaseResult<ReleaseTitleResult>.NotFound(
                "Release title not found.");
        }

        // Composite FKs make Tracks depend on this association; removing
        // it while Tracks reference the Title would orphan the tracklist.
        var tracks = await releaseStore.ListTracksByReleaseAsync(
            command.ReleaseId, cancellationToken);
        if (tracks.Any(track => track.TitleId == command.TitleId))
        {
            return UseCaseResult<ReleaseTitleResult>.Conflict(
                "Tracks in this release still reference the title; " +
                "remove or retarget them first.");
        }

        var title = await titleStore.FindByIdAsync(
            command.TitleId, includeDeleted: true, cancellationToken);
        var beforeJson = ReleaseRecordingSnapshot.Serialize(existing);
        releaseStore.RemoveTitle(existing);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(),
            nameof(ReleaseTitle), existing.Id, "remove", beforeJson,
            ReleaseRecordingSnapshot.Removed(existing.Id),
            () => ToResult(existing, title), cancellationToken);
    }

    public async Task<UseCaseResult<ReleaseMediumResult>> HandleAsync(
        AddReleaseMediumCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<ReleaseMediumResult>.Forbidden(ForbiddenMessage);
        }

        var release = await releaseStore.FindByIdAsync(
            command.ReleaseId, includeDeleted: false, cancellationToken);
        if (release is null)
        {
            return UseCaseResult<ReleaseMediumResult>.NotFound("Release not found.");
        }

        var format = await ValidateFormatAsync(
            command.ReleaseFormatId, cancellationToken);
        if (format.Error is not null)
        {
            return format.Error;
        }

        var media = await releaseStore.ListMediaAsync(
            command.ReleaseId, includeDeleted: false, cancellationToken);
        if (media.Any(medium => medium.Position == command.Position))
        {
            return UseCaseResult<ReleaseMediumResult>.Conflict(
                "A live medium already occupies this position in the release.");
        }

        ReleaseMedium medium;
        try
        {
            medium = ReleaseMedium.Create(
                command.ReleaseId, command.ReleaseFormatId, command.Position,
                command.Identifier, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<ReleaseMediumResult>.ValidationFailed(
                exception.Message);
        }

        releaseStore.AddMedium(medium);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(),
            nameof(ReleaseMedium), medium.Id, "create", beforeJson: null,
            ReleaseRecordingSnapshot.Serialize(medium),
            () => ToResult(medium, format.Format), cancellationToken);
    }

    public async Task<UseCaseResult<ReleaseMediumResult>> HandleAsync(
        UpdateReleaseMediumCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<ReleaseMediumResult>.Forbidden(ForbiddenMessage);
        }

        var medium = await releaseStore.FindMediumByIdAsync(
            command.ReleaseMediumId, includeDeleted: false, cancellationToken);
        if (medium is null)
        {
            return UseCaseResult<ReleaseMediumResult>.NotFound(
                "Release medium not found.");
        }

        var format = await ValidateFormatAsync(
            command.ReleaseFormatId, cancellationToken);
        if (format.Error is not null)
        {
            return format.Error;
        }

        var media = await releaseStore.ListMediaAsync(
            medium.ReleaseId, includeDeleted: false, cancellationToken);
        if (media.Any(other =>
                other.Id != medium.Id && other.Position == command.Position))
        {
            return UseCaseResult<ReleaseMediumResult>.Conflict(
                "A live medium already occupies this position in the release.");
        }

        return await ExecuteMediumAsync(command.Actor, command.ReleaseMediumId,
            "update",
            (target, now) => target.Update(
                command.ReleaseFormatId, command.Position, command.Identifier, now),
            cancellationToken);
    }

    public Task<UseCaseResult<ReleaseMediumResult>> HandleAsync(
        SoftDeleteReleaseMediumCommand command, CancellationToken cancellationToken) =>
        ExecuteMediumAsync(command.Actor, command.ReleaseMediumId, "soft_delete",
            (medium, now) => medium.SoftDelete(now), cancellationToken);

    public async Task<UseCaseResult<ReleaseMediumResult>> HandleAsync(
        RestoreReleaseMediumCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<ReleaseMediumResult>.Forbidden(ForbiddenMessage);
        }

        var medium = await releaseStore.FindMediumByIdAsync(
            command.ReleaseMediumId, includeDeleted: true, cancellationToken);
        if (medium is null)
        {
            return UseCaseResult<ReleaseMediumResult>.NotFound(
                "Release medium not found.");
        }

        var media = await releaseStore.ListMediaAsync(
            medium.ReleaseId, includeDeleted: false, cancellationToken);
        if (media.Any(other =>
                other.Id != medium.Id && other.Position == medium.Position))
        {
            return UseCaseResult<ReleaseMediumResult>.Conflict(
                "A live medium already occupies this position in the release.");
        }

        return await ExecuteMediumAsync(command.Actor, command.ReleaseMediumId,
            "restore", (target, now) => target.Restore(now), cancellationToken);
    }

    public async Task<UseCaseResult<TrackResult>> HandleAsync(
        AddTrackCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<TrackResult>.Forbidden(ForbiddenMessage);
        }

        var medium = await releaseStore.FindMediumByIdAsync(
            command.ReleaseMediumId, includeDeleted: false, cancellationToken);
        if (medium is null)
        {
            return UseCaseResult<TrackResult>.NotFound("Release medium not found.");
        }

        var validation = await ValidateTrackTargetAsync(
            medium, command.TitleId, command.RecordingVersionId, cancellationToken);
        if (validation.Error is not null)
        {
            return validation.Error;
        }

        var artistIds = (command.ArtistIds ?? []).Distinct().ToList();
        var artists = new List<Artist>();
        foreach (var artistId in artistIds)
        {
            var artist = await artistStore.FindByIdAsync(
                artistId, includeDeleted: false, cancellationToken);
            if (artist is null)
            {
                return UseCaseResult<TrackResult>.NotFound("Artist not found.");
            }

            artists.Add(artist);
        }

        var tracks = await releaseStore.ListTracksByMediumAsync(
            command.ReleaseMediumId, includeDeleted: false, cancellationToken);
        if (tracks.Any(track => track.Position == command.Position))
        {
            return UseCaseResult<TrackResult>.Conflict(
                "A live track already occupies this position in the medium.");
        }

        var now = timeProvider.GetUtcNow();
        Track track;
        try
        {
            track = Track.Create(
                medium.Id, medium.ReleaseId, command.TitleId,
                command.RecordingVersionId, command.Position, now);
        }
        catch (DomainException exception)
        {
            return UseCaseResult<TrackResult>.ValidationFailed(exception.Message);
        }

        releaseStore.AddTrack(track);
        var trackArtists = new List<TrackArtistResult>();
        var position = 1;
        foreach (var artist in artists)
        {
            var trackArtist = TrackArtist.Create(track.Id, artist.Id, position++, now);
            releaseStore.AddTrackArtist(trackArtist);
            trackArtists.Add(ToResult(trackArtist, artist));
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(Track), track.Id,
            "create", beforeJson: null, ReleaseRecordingSnapshot.Serialize(track),
            () => ToResult(track, validation.Version!, validation.Recording!,
                trackArtists),
            cancellationToken);
    }

    public async Task<UseCaseResult<TrackResult>> HandleAsync(
        UpdateTrackCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<TrackResult>.Forbidden(ForbiddenMessage);
        }

        var track = await releaseStore.FindTrackByIdAsync(
            command.TrackId, includeDeleted: false, cancellationToken);
        if (track is null)
        {
            return UseCaseResult<TrackResult>.NotFound("Track not found.");
        }

        var medium = await releaseStore.FindMediumByIdAsync(
            track.ReleaseMediumId, includeDeleted: true, cancellationToken);
        var validation = await ValidateTrackTargetAsync(
            medium!, command.TitleId, command.RecordingVersionId, cancellationToken);
        if (validation.Error is not null)
        {
            return validation.Error;
        }

        var tracks = await releaseStore.ListTracksByMediumAsync(
            track.ReleaseMediumId, includeDeleted: false, cancellationToken);
        if (tracks.Any(other =>
                other.Id != track.Id && other.Position == command.Position))
        {
            return UseCaseResult<TrackResult>.Conflict(
                "A live track already occupies this position in the medium.");
        }

        return await ExecuteTrackAsync(command.Actor, command.TrackId, "update",
            (target, now) => target.Update(
                command.TitleId, command.RecordingVersionId, command.Position, now),
            cancellationToken);
    }

    public Task<UseCaseResult<TrackResult>> HandleAsync(
        SoftDeleteTrackCommand command, CancellationToken cancellationToken) =>
        ExecuteTrackAsync(command.Actor, command.TrackId, "soft_delete",
            (track, now) => track.SoftDelete(now), cancellationToken);

    public async Task<UseCaseResult<TrackResult>> HandleAsync(
        RestoreTrackCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<TrackResult>.Forbidden(ForbiddenMessage);
        }

        var track = await releaseStore.FindTrackByIdAsync(
            command.TrackId, includeDeleted: true, cancellationToken);
        if (track is null)
        {
            return UseCaseResult<TrackResult>.NotFound("Track not found.");
        }

        var tracks = await releaseStore.ListTracksByMediumAsync(
            track.ReleaseMediumId, includeDeleted: false, cancellationToken);
        if (tracks.Any(other =>
                other.Id != track.Id && other.Position == track.Position))
        {
            return UseCaseResult<TrackResult>.Conflict(
                "A live track already occupies this position in the medium.");
        }

        return await ExecuteTrackAsync(command.Actor, command.TrackId, "restore",
            (target, now) => target.Restore(now), cancellationToken);
    }

    public async Task<UseCaseResult<TrackArtistResult>> HandleAsync(
        AddTrackArtistCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<TrackArtistResult>.Forbidden(ForbiddenMessage);
        }

        var track = await releaseStore.FindTrackByIdAsync(
            command.TrackId, includeDeleted: false, cancellationToken);
        if (track is null)
        {
            return UseCaseResult<TrackArtistResult>.NotFound("Track not found.");
        }

        var artist = await artistStore.FindByIdAsync(
            command.ArtistId, includeDeleted: false, cancellationToken);
        if (artist is null)
        {
            return UseCaseResult<TrackArtistResult>.NotFound("Artist not found.");
        }

        var existing = await releaseStore.FindTrackArtistAsync(
            command.TrackId, command.ArtistId, cancellationToken);
        if (existing is not null)
        {
            return UseCaseResult<TrackArtistResult>.Conflict(
                "The artist is already associated with this track.");
        }

        TrackArtist trackArtist;
        try
        {
            trackArtist = TrackArtist.Create(
                command.TrackId, command.ArtistId, command.DisplayPosition,
                timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<TrackArtistResult>.ValidationFailed(
                exception.Message);
        }

        releaseStore.AddTrackArtist(trackArtist);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(),
            nameof(TrackArtist), trackArtist.Id, "create", beforeJson: null,
            ReleaseRecordingSnapshot.Serialize(trackArtist),
            () => ToResult(trackArtist, artist), cancellationToken);
    }

    public async Task<UseCaseResult<TrackArtistResult>> HandleAsync(
        RemoveTrackArtistCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<TrackArtistResult>.Forbidden(ForbiddenMessage);
        }

        var track = await releaseStore.FindTrackByIdAsync(
            command.TrackId, includeDeleted: false, cancellationToken);
        if (track is null)
        {
            return UseCaseResult<TrackArtistResult>.NotFound("Track not found.");
        }

        var existing = await releaseStore.FindTrackArtistAsync(
            command.TrackId, command.ArtistId, cancellationToken);
        if (existing is null)
        {
            return UseCaseResult<TrackArtistResult>.NotFound(
                "Track artist not found.");
        }

        // Q11 keeps holding while the owning Release is Published.
        var release = await releaseStore.FindByIdAsync(
            track.ReleaseId, includeDeleted: true, cancellationToken);
        if (release?.Status == CatalogStatus.Published)
        {
            var artists = await releaseStore.ListTrackArtistsAsync(
                [track.Id], cancellationToken);
            if (artists.Count <= 1)
            {
                return UseCaseResult<TrackArtistResult>.ValidationFailed(
                    "A track in a published release requires at least one artist.");
            }
        }

        var artist = await artistStore.FindByIdAsync(
            command.ArtistId, includeDeleted: true, cancellationToken);
        var beforeJson = ReleaseRecordingSnapshot.Serialize(existing);
        releaseStore.RemoveTrackArtist(existing);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(),
            nameof(TrackArtist), existing.Id, "remove", beforeJson,
            ReleaseRecordingSnapshot.Removed(existing.Id),
            () => ToResult(existing, artist), cancellationToken);
    }

    internal static ReleaseTitleResult ToResult(ReleaseTitle title, Title? target) =>
        new(title.Id, title.ReleaseId, title.TitleId, target?.Name ?? string.Empty,
            title.DisplayPosition, title.CreatedAt, title.UpdatedAt,
            target?.Status.ToStorageValue());

    internal static ReleaseMediumResult ToResult(
        ReleaseMedium medium, ReleaseFormat? format) => new(
        medium.Id, medium.ReleaseId, medium.ReleaseFormatId,
        format?.Code ?? string.Empty, medium.Position, medium.Identifier,
        medium.IsDeleted, medium.CreatedAt, medium.UpdatedAt);

    internal static TrackArtistResult ToResult(TrackArtist artist, Artist? target) =>
        new(artist.Id, artist.TrackId, artist.ArtistId, target?.Name ?? string.Empty,
            artist.DisplayPosition, artist.CreatedAt, artist.UpdatedAt,
            target?.Status.ToStorageValue());

    internal static TrackResult ToResult(
        Track track, RecordingVersion version, Recording recording,
        IReadOnlyList<TrackArtistResult> artists) => new(
        track.Id, track.ReleaseMediumId, track.ReleaseId, track.TitleId,
        track.RecordingVersionId, recording.Id, recording.SongId, track.Position,
        artists, track.IsDeleted, track.CreatedAt, track.UpdatedAt,
        recording.Status.ToStorageValue());

    private async Task<UseCaseResult<ReleaseResult>?> ValidatePublishableAsync(
        ActorContext actor, Guid releaseId, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            return UseCaseResult<ReleaseResult>.Forbidden(ForbiddenMessage);
        }

        var titles = await releaseStore.ListTitlesAsync(releaseId, cancellationToken);
        if (titles.Count == 0)
        {
            return UseCaseResult<ReleaseResult>.ValidationFailed(
                "A release requires at least one title before publication.");
        }

        // Q11: every live Track needs at least one explicit Artist
        // before the Release is published (Draft-only exception).
        var tracks = await releaseStore.ListTracksByReleaseAsync(
            releaseId, cancellationToken);
        if (tracks.Count > 0)
        {
            var artists = await releaseStore.ListTrackArtistsAsync(
                tracks.Select(track => track.Id).ToList(), cancellationToken);
            var tracksWithArtist = artists.Select(artist => artist.TrackId).ToHashSet();
            if (tracks.Any(track => !tracksWithArtist.Contains(track.Id)))
            {
                return UseCaseResult<ReleaseResult>.ValidationFailed(
                    "Every track requires at least one artist before the " +
                    "release is published.");
            }
        }

        return null;
    }

    private async Task<(ReleaseFormat? Format, UseCaseResult<ReleaseMediumResult>? Error)>
        ValidateFormatAsync(Guid formatId, CancellationToken cancellationToken)
    {
        var format = await releaseStore.FindFormatByIdAsync(
            formatId, includeDeleted: false, cancellationToken);
        if (format is null)
        {
            return (null, UseCaseResult<ReleaseMediumResult>.NotFound(
                "Release format not found."));
        }

        if (!format.IsActive)
        {
            return (format, UseCaseResult<ReleaseMediumResult>.ValidationFailed(
                "The release format is inactive and cannot be assigned."));
        }

        return (format, null);
    }

    private async Task<(
        RecordingVersion? Version, Recording? Recording,
        UseCaseResult<TrackResult>? Error)> ValidateTrackTargetAsync(
        ReleaseMedium medium, Guid titleId, Guid recordingVersionId,
        CancellationToken cancellationToken)
    {
        var title = await titleStore.FindByIdAsync(
            titleId, includeDeleted: false, cancellationToken);
        if (title is null)
        {
            return (null, null,
                UseCaseResult<TrackResult>.NotFound("Title not found."));
        }

        // The Track's Title must belong to the Release owning the medium;
        // composite FKs enforce the same rule in persistence (P1-A). No
        // TitleSong membership is required, so bonus tracks are
        // Track-only rows (Q5).
        var releaseTitle = await releaseStore.FindTitleAsync(
            medium.ReleaseId, titleId, cancellationToken);
        if (releaseTitle is null)
        {
            return (null, null, UseCaseResult<TrackResult>.ValidationFailed(
                "The track title is not associated with the release " +
                "owning this medium."));
        }

        var version = await recordingStore.FindVersionByIdAsync(
            recordingVersionId, includeDeleted: false, cancellationToken);
        if (version is null)
        {
            return (null, null, UseCaseResult<TrackResult>.NotFound(
                "Recording version not found."));
        }

        var recording = await recordingStore.FindByIdAsync(
            version.RecordingId, includeDeleted: true, cancellationToken);
        return (version, recording, null);
    }

    private async Task<UseCaseResult<ReleaseFormatResult>> ExecuteFormatAsync(
        ActorContext actor, Guid formatId, string operation,
        Action<ReleaseFormat, DateTimeOffset> mutate,
        CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(ReleaseFormat),
                formatId, operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<ReleaseFormatResult>.Forbidden(ForbiddenMessage);
        }

        var format = await releaseStore.FindFormatByIdAsync(
            formatId, includeDeleted: true, cancellationToken);
        if (format is null)
        {
            return UseCaseResult<ReleaseFormatResult>.NotFound(
                "Release format not found.");
        }

        if (operation == "restore")
        {
            var conflict = await releaseStore.FindLiveFormatByCodeAsync(
                format.Code, cancellationToken);
            if (conflict is not null && conflict.Id != format.Id)
            {
                return UseCaseResult<ReleaseFormatResult>.Conflict(
                    "A live release format with the same code already exists.");
            }
        }

        var beforeJson = ReleaseRecordingSnapshot.Serialize(format);
        try
        {
            mutate(format, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(ReleaseFormat),
                formatId, operation, exception.Message, cancellationToken);
            return UseCaseResult<ReleaseFormatResult>.ValidationFailed(
                exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(ReleaseFormat),
            format.Id, operation, beforeJson,
            ReleaseRecordingSnapshot.Serialize(format),
            () => ReleaseFormatResult.From(format), cancellationToken);
    }

    private async Task<UseCaseResult<ReleaseResult>> ExecuteReleaseAsync(
        ActorContext actor, Guid releaseId, string operation,
        Action<Release, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Release),
                releaseId, operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<ReleaseResult>.Forbidden(ForbiddenMessage);
        }

        var release = await releaseStore.FindByIdAsync(
            releaseId, includeDeleted: true, cancellationToken);
        if (release is null)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Release),
                releaseId, operation, "Release not found.", cancellationToken);
            return UseCaseResult<ReleaseResult>.NotFound("Release not found.");
        }

        var beforeJson = ReleaseRecordingSnapshot.Serialize(release);
        try
        {
            mutate(release, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Release),
                releaseId, operation, exception.Message, cancellationToken);
            return UseCaseResult<ReleaseResult>.ValidationFailed(exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Release),
            release.Id, operation, beforeJson,
            ReleaseRecordingSnapshot.Serialize(release),
            () => ReleaseResult.From(release), cancellationToken);
    }

    private async Task<UseCaseResult<ReleaseMediumResult>> ExecuteMediumAsync(
        ActorContext actor, Guid mediumId, string operation,
        Action<ReleaseMedium, DateTimeOffset> mutate,
        CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(ReleaseMedium),
                mediumId, operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<ReleaseMediumResult>.Forbidden(ForbiddenMessage);
        }

        var medium = await releaseStore.FindMediumByIdAsync(
            mediumId, includeDeleted: true, cancellationToken);
        if (medium is null)
        {
            return UseCaseResult<ReleaseMediumResult>.NotFound(
                "Release medium not found.");
        }

        var format = await releaseStore.FindFormatByIdAsync(
            medium.ReleaseFormatId, includeDeleted: true, cancellationToken);
        var beforeJson = ReleaseRecordingSnapshot.Serialize(medium);
        try
        {
            mutate(medium, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(ReleaseMedium),
                mediumId, operation, exception.Message, cancellationToken);
            return UseCaseResult<ReleaseMediumResult>.ValidationFailed(
                exception.Message);
        }

        if (operation == "update")
        {
            format = await releaseStore.FindFormatByIdAsync(
                medium.ReleaseFormatId, includeDeleted: true, cancellationToken);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(ReleaseMedium),
            medium.Id, operation, beforeJson,
            ReleaseRecordingSnapshot.Serialize(medium),
            () => ToResult(medium, format), cancellationToken);
    }

    private async Task<UseCaseResult<TrackResult>> ExecuteTrackAsync(
        ActorContext actor, Guid trackId, string operation,
        Action<Track, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Track),
                trackId, operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<TrackResult>.Forbidden(ForbiddenMessage);
        }

        var track = await releaseStore.FindTrackByIdAsync(
            trackId, includeDeleted: true, cancellationToken);
        if (track is null)
        {
            return UseCaseResult<TrackResult>.NotFound("Track not found.");
        }

        var beforeJson = ReleaseRecordingSnapshot.Serialize(track);
        try
        {
            mutate(track, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Track),
                trackId, operation, exception.Message, cancellationToken);
            return UseCaseResult<TrackResult>.ValidationFailed(exception.Message);
        }

        var version = await recordingStore.FindVersionByIdAsync(
            track.RecordingVersionId, includeDeleted: true, cancellationToken);
        var recording = version is null
            ? null
            : await recordingStore.FindByIdAsync(
                version.RecordingId, includeDeleted: true, cancellationToken);
        var artistResults = await BuildTrackArtistResultsAsync(
            track.Id, includeUnpublished: true, cancellationToken);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Track),
            track.Id, operation, beforeJson,
            ReleaseRecordingSnapshot.Serialize(track),
            () => ToResult(track, version!, recording!, artistResults),
            cancellationToken);
    }

    internal async Task<IReadOnlyList<TrackArtistResult>> BuildTrackArtistResultsAsync(
        Guid trackId, bool includeUnpublished, CancellationToken cancellationToken)
    {
        var associations = await releaseStore.ListTrackArtistsAsync(
            [trackId], cancellationToken);
        var results = new List<TrackArtistResult>();
        foreach (var association in associations)
        {
            var artist = await artistStore.FindByIdAsync(
                association.ArtistId, includeDeleted: false, cancellationToken);
            if (artist is null ||
                (!includeUnpublished && artist.Status != CatalogStatus.Published))
            {
                continue;
            }

            results.Add(ToResult(association, artist));
        }

        return results;
    }
}

public sealed class ReleaseQueryHandlers(
    IReleaseStore releaseStore,
    IRecordingStore recordingStore,
    ITitleStore titleStore,
    IArtistStore artistStore)
{
    public async Task<UseCaseResult<IReadOnlyList<ReleaseFormatResult>>> HandleAsync(
        ListReleaseFormatsQuery query, CancellationToken cancellationToken)
    {
        var formats = await releaseStore.ListFormatsAsync(
            includeInactive: query.Actor?.IsAdmin == true, cancellationToken,
            includeDeleted: query.Actor?.IsAdmin == true && query.IncludeDeleted);
        return UseCaseResult<IReadOnlyList<ReleaseFormatResult>>.Success(
            formats.Select(ReleaseFormatResult.From).ToList());
    }

    public async Task<UseCaseResult<ReleaseResult>> HandleAsync(
        GetReleaseQuery query, CancellationToken cancellationToken)
    {
        var release = await FindVisibleAsync(
            query.Actor, query.ReleaseId, cancellationToken);
        return release is null
            ? UseCaseResult<ReleaseResult>.NotFound("Release not found.")
            : UseCaseResult<ReleaseResult>.Success(ReleaseResult.From(release));
    }

    public async Task<UseCaseResult<SearchReleasesResult>> HandleAsync(
        SearchReleasesQuery query, CancellationToken cancellationToken)
    {
        if (!CatalogUseCaseSupport.IsValidPage(query.Page, query.PageSize))
        {
            return UseCaseResult<SearchReleasesResult>.ValidationFailed(
                "Page must be at least 1 and page size between 1 and 100.");
        }

        var (items, totalCount) = await releaseStore.SearchAsync(
            query.SearchTerm, includeUnpublished: query.Actor?.IsAdmin == true,
            query.Page, query.PageSize, cancellationToken);
        return UseCaseResult<SearchReleasesResult>.Success(new SearchReleasesResult(
            items.Select(ReleaseResult.From).ToList(),
            query.Page, query.PageSize, totalCount));
    }

    public async Task<UseCaseResult<IReadOnlyList<ReleaseTitleResult>>> HandleAsync(
        ListReleaseTitlesQuery query, CancellationToken cancellationToken)
    {
        var isAdmin = query.Actor?.IsAdmin == true;
        var release = await FindVisibleAsync(
            query.Actor, query.ReleaseId, cancellationToken);
        if (release is null)
        {
            return UseCaseResult<IReadOnlyList<ReleaseTitleResult>>.NotFound(
                "Release not found.");
        }

        var associations = await releaseStore.ListTitlesAsync(
            query.ReleaseId, cancellationToken);
        var results = new List<ReleaseTitleResult>();
        foreach (var association in associations)
        {
            var title = await titleStore.FindByIdAsync(
                association.TitleId, includeDeleted: false, cancellationToken);
            if (title is null ||
                (!isAdmin && title.Status != CatalogStatus.Published))
            {
                continue;
            }

            results.Add(ReleaseCommandHandlers.ToResult(association, title));
        }

        return UseCaseResult<IReadOnlyList<ReleaseTitleResult>>.Success(results);
    }

    public async Task<UseCaseResult<IReadOnlyList<ReleaseMediumResult>>> HandleAsync(
        ListReleaseMediaQuery query, CancellationToken cancellationToken)
    {
        var release = await FindVisibleAsync(
            query.Actor, query.ReleaseId, cancellationToken);
        if (release is null)
        {
            return UseCaseResult<IReadOnlyList<ReleaseMediumResult>>.NotFound(
                "Release not found.");
        }

        var media = await releaseStore.ListMediaAsync(
            query.ReleaseId, includeDeleted: false, cancellationToken);
        var results = new List<ReleaseMediumResult>();
        foreach (var medium in media)
        {
            var format = await releaseStore.FindFormatByIdAsync(
                medium.ReleaseFormatId, includeDeleted: true, cancellationToken);
            results.Add(ReleaseCommandHandlers.ToResult(medium, format));
        }

        return UseCaseResult<IReadOnlyList<ReleaseMediumResult>>.Success(results);
    }

    /// <summary>
    /// Tracklist of one medium. Publicly the owning Release must be
    /// Published and tracks whose Title or Recording is unpublished are
    /// omitted (P2-14/P2-18 visibility).
    /// </summary>
    public async Task<UseCaseResult<IReadOnlyList<TrackResult>>> HandleAsync(
        ListTracksQuery query, CancellationToken cancellationToken)
    {
        var isAdmin = query.Actor?.IsAdmin == true;
        var medium = await releaseStore.FindMediumByIdAsync(
            query.ReleaseMediumId, includeDeleted: false, cancellationToken);
        if (medium is null)
        {
            return UseCaseResult<IReadOnlyList<TrackResult>>.NotFound(
                "Release medium not found.");
        }

        var release = await FindVisibleAsync(
            query.Actor, medium.ReleaseId, cancellationToken);
        if (release is null)
        {
            return UseCaseResult<IReadOnlyList<TrackResult>>.NotFound(
                "Release medium not found.");
        }

        var tracks = await releaseStore.ListTracksByMediumAsync(
            query.ReleaseMediumId, includeDeleted: false, cancellationToken);
        var results = new List<TrackResult>();
        foreach (var track in tracks)
        {
            var version = await recordingStore.FindVersionByIdAsync(
                track.RecordingVersionId, includeDeleted: false, cancellationToken);
            if (version is null)
            {
                continue;
            }

            var recording = await recordingStore.FindByIdAsync(
                version.RecordingId, includeDeleted: false, cancellationToken);
            if (recording is null ||
                (!isAdmin && recording.Status != CatalogStatus.Published))
            {
                continue;
            }

            var title = await titleStore.FindByIdAsync(
                track.TitleId, includeDeleted: false, cancellationToken);
            if (title is null ||
                (!isAdmin && title.Status != CatalogStatus.Published))
            {
                continue;
            }

            var associations = await releaseStore.ListTrackArtistsAsync(
                [track.Id], cancellationToken);
            var artistResults = new List<TrackArtistResult>();
            foreach (var association in associations)
            {
                var artist = await artistStore.FindByIdAsync(
                    association.ArtistId, includeDeleted: false, cancellationToken);
                if (artist is null ||
                    (!isAdmin && artist.Status != CatalogStatus.Published))
                {
                    continue;
                }

                artistResults.Add(
                    ReleaseCommandHandlers.ToResult(association, artist));
            }

            results.Add(ReleaseCommandHandlers.ToResult(
                track, version, recording, artistResults));
        }

        return UseCaseResult<IReadOnlyList<TrackResult>>.Success(results);
    }

    private async Task<Release?> FindVisibleAsync(
        ActorContext? actor, Guid releaseId, CancellationToken cancellationToken)
    {
        var release = await releaseStore.FindByIdAsync(
            releaseId, includeDeleted: false, cancellationToken);
        if (release is null ||
            (actor?.IsAdmin != true && release.Status != CatalogStatus.Published))
        {
            return null;
        }

        return release;
    }
}
