using System.Text.Json;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.Artists;

public sealed record ArtistResult(
    Guid Id,
    string Name,
    string Type,
    string? OriginCountryCode,
    string? OriginCity,
    PartialDateResult? FormedDate,
    PartialDateResult? EndedDate,
    string? Biography,
    bool HasChronologyWarning,
    string Status,
    bool IsDeleted,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? FirstPublishedAt,
    DateTimeOffset? PublishedAt,
    Guid? MergedIntoId = null)
{
    public static ArtistResult From(Artist artist) => new(
        artist.Id,
        artist.Name,
        artist.Type.ToStorageValue(),
        artist.OriginCountryCode,
        artist.OriginCity,
        PartialDateResult.From(artist.FormedDate),
        PartialDateResult.From(artist.EndedDate),
        artist.Biography,
        artist.HasDefiniteChronologyWarning,
        artist.Status.ToStorageValue(),
        artist.IsDeleted,
        artist.CreatedAt,
        artist.UpdatedAt,
        artist.FirstPublishedAt,
        artist.PublishedAt,
        artist.MergedIntoId);
}

public sealed record CreateArtistCommand(
    ActorContext Actor, string Name,
    string? OriginCountryCode = null, string? OriginCity = null,
    PartialDateInput? FormedDate = null, PartialDateInput? EndedDate = null,
    string? Biography = null, string? Type = null);

public sealed record RenameArtistCommand(ActorContext Actor, Guid ArtistId, string Name);

public sealed record UpdateArtistDetailsCommand(
    ActorContext Actor, Guid ArtistId,
    string? OriginCountryCode, string? OriginCity,
    PartialDateInput? FormedDate, PartialDateInput? EndedDate,
    string? Biography);

public sealed record PublishArtistCommand(ActorContext Actor, Guid ArtistId);

public sealed record ArchiveArtistCommand(ActorContext Actor, Guid ArtistId);

public sealed record RepublishArtistCommand(ActorContext Actor, Guid ArtistId);

public sealed record SoftDeleteArtistCommand(ActorContext Actor, Guid ArtistId);

public sealed record RestoreArtistCommand(ActorContext Actor, Guid ArtistId);

/// <summary>Actor is null for anonymous public reads (Published only, P2-14).</summary>
public sealed record GetArtistQuery(ActorContext? Actor, Guid ArtistId);

public sealed record SearchArtistsQuery(
    ActorContext? Actor,
    string? SearchTerm,
    int Page,
    int PageSize);

public sealed record SearchArtistsResult(
    IReadOnlyList<ArtistResult> Items,
    int Page,
    int PageSize,
    int TotalCount);

/// <summary>Structural before/after snapshot stored in audit events.</summary>
internal static class ArtistSnapshot
{
    public static string Serialize(Artist artist) => JsonSerializer.Serialize(new
    {
        id = artist.Id,
        name = artist.Name,
        type = artist.Type.ToStorageValue(),
        originCountryCode = artist.OriginCountryCode,
        originCity = artist.OriginCity,
        formedDate = artist.FormedDate?.Value,
        formedDatePrecision = artist.FormedDate?.PrecisionStorageValue,
        endedDate = artist.EndedDate?.Value,
        endedDatePrecision = artist.EndedDate?.PrecisionStorageValue,
        // Q9 redaction: long text is audited by length only.
        biographyLength = artist.Biography?.Length,
        status = artist.Status.ToStorageValue(),
        isDeleted = artist.IsDeleted,
        createdAt = artist.CreatedAt,
        updatedAt = artist.UpdatedAt,
        firstPublishedAt = artist.FirstPublishedAt,
        publishedAt = artist.PublishedAt,
    });
}
