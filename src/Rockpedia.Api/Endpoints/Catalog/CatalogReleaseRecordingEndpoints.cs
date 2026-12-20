using Rockpedia.Application.Common;
using Rockpedia.Application.Releases;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record CreateRecordingRequest(
    Guid SongId, string? DisplayName = null, Guid[]? ArtistIds = null,
    PartialDateRequest? RecordingDate = null, string? RecordingLocation = null);
public sealed record RenameRecordingRequest(string? DisplayName = null);
public sealed record UpdateRecordingDetailsRequest(
    PartialDateRequest? RecordingDate = null, string? RecordingLocation = null);
public sealed record AddRecordingArtistRequest(
    Guid ArtistId, int? DisplayPosition = null);
public sealed record AddRecordingVersionRequest(
    string Name, string Kind, bool MakeDefault = false);
public sealed record UpdateRecordingVersionRequest(string Name, string Kind);
public sealed record AddRecordingCreditRequest(
    Guid PersonId, Guid RoleId, string? CreditedAs = null,
    string? CreditDetail = null, int? DisplayOrder = null);
public sealed record UpdateRecordingCreditRequest(
    string? CreditedAs = null, string? CreditDetail = null,
    int? DisplayOrder = null);
public sealed record CreateReleaseFormatRequest(
    string Code, string Name, int DisplayOrder = 0);
public sealed record RenameReleaseFormatRequest(string Name);
public sealed record SetReleaseFormatDisplayOrderRequest(int DisplayOrder);
public sealed record CreateReleaseRequest(
    string? EditionName = null, PartialDateInput? ReleaseDate = null,
    string? CountryCode = null, Guid[]? TitleIds = null,
    string? RecordLabel = null, string? CatalogNumber = null,
    string? Barcode = null);
public sealed record UpdateReleaseRequest(
    string? EditionName = null, PartialDateInput? ReleaseDate = null,
    string? CountryCode = null, string? RecordLabel = null,
    string? CatalogNumber = null, string? Barcode = null);
public sealed record AddReleaseTitleRequest(
    Guid TitleId, int? DisplayPosition = null);
public sealed record AddReleaseMediumRequest(
    Guid ReleaseFormatId, int Position, string? Identifier = null);
public sealed record UpdateReleaseMediumRequest(
    Guid ReleaseFormatId, int Position, string? Identifier = null);
public sealed record AddTrackRequest(
    Guid TitleId, Guid RecordingVersionId, int Position,
    Guid[]? ArtistIds = null);
public sealed record UpdateTrackRequest(
    Guid TitleId, Guid RecordingVersionId, int Position);
public sealed record AddTrackArtistRequest(
    Guid ArtistId, int? DisplayPosition = null);

/// <summary>
/// Release/Recording endpoints: public reads run as a visitor and only
/// see Published records; writes use the development Admin actor and
/// fail closed with 404 outside Development until Auth-Gateway
/// authentication lands in the final phase.
/// </summary>
public static class CatalogReleaseRecordingEndpoints
{
    public static void MapCatalogReleaseRecordingEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/catalog/recordings").WithTags("Catalog Recordings");

        group.MapPost("/", async (
            CreateRecordingRequest request,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new CreateRecordingCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext), request.SongId, request.DisplayName,
                            request.ArtistIds, request.RecordingDate?.ToInput(),
                            request.RecordingLocation),
                        cancellationToken),
                    successStatusCode: 201));

        group.MapGet("/{recordingId:guid}", async (
            Guid recordingId,
            RecordingQueryHandlers handlers,
            bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetRecordingQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), recordingId),
                cancellationToken)));

        group.MapPut("/{recordingId:guid}", async (
            Guid recordingId,
            RenameRecordingRequest request,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new RenameRecordingCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), recordingId, request.DisplayName),
                        cancellationToken)));

        group.MapPut("/{recordingId:guid}/details", async (
            Guid recordingId,
            UpdateRecordingDetailsRequest request,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new UpdateRecordingDetailsCommand(
                            CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                            recordingId, request.RecordingDate?.ToInput(),
                            request.RecordingLocation),
                        cancellationToken)));

        group.MapPost("/{recordingId:guid}/publish", async (
            Guid recordingId,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new PublishRecordingCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), recordingId),
                        cancellationToken)));

        group.MapPost("/{recordingId:guid}/archive", async (
            Guid recordingId,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new ArchiveRecordingCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), recordingId),
                        cancellationToken)));

        group.MapPost("/{recordingId:guid}/republish", async (
            Guid recordingId,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new RepublishRecordingCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), recordingId),
                        cancellationToken)));

        group.MapPost("/{recordingId:guid}/restore", async (
            Guid recordingId,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new RestoreRecordingCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), recordingId),
                        cancellationToken)));

        group.MapDelete("/{recordingId:guid}", async (
            Guid recordingId,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new SoftDeleteRecordingCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), recordingId),
                        cancellationToken)));

        group.MapGet("/{recordingId:guid}/artists", async (
            Guid recordingId,
            RecordingQueryHandlers handlers,
            bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListRecordingArtistsQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), recordingId),
                cancellationToken)));

        group.MapPost("/{recordingId:guid}/artists", async (
            Guid recordingId,
            AddRecordingArtistRequest request,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddRecordingArtistCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), recordingId, request.ArtistId, request.DisplayPosition),
                        cancellationToken),
                    successStatusCode: 201));

        group.MapDelete("/{recordingId:guid}/artists/{artistId:guid}", async (
            Guid recordingId,
            Guid artistId,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new RemoveRecordingArtistCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), recordingId, artistId),
                        cancellationToken)));

        group.MapGet("/{recordingId:guid}/versions", async (
            Guid recordingId,
            RecordingQueryHandlers handlers,
            bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListRecordingVersionsQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), recordingId),
                cancellationToken)));

        group.MapPost("/{recordingId:guid}/versions", async (
            Guid recordingId,
            AddRecordingVersionRequest request,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddRecordingVersionCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), recordingId, request.Name, request.Kind, request.MakeDefault),
                        cancellationToken),
                    successStatusCode: 201));

        group.MapGet("/{recordingId:guid}/credits", async (
            Guid recordingId,
            RecordingQueryHandlers handlers,
            bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListRecordingCreditsQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), recordingId),
                cancellationToken)));

        group.MapPost("/{recordingId:guid}/credits", async (
            Guid recordingId,
            AddRecordingCreditRequest request,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddRecordingCreditCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), recordingId, request.PersonId, request.RoleId, request.CreditedAs, request.CreditDetail, request.DisplayOrder),
                        cancellationToken),
                    successStatusCode: 201));

        group = app.MapGroup("/api/catalog/songs").WithTags("Catalog Recordings");

        group.MapGet("/{songId:guid}/recordings", async (
            Guid songId,
            RecordingQueryHandlers handlers,
            bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListRecordingsBySongQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), songId),
                cancellationToken)));

        group = app.MapGroup("/api/catalog/recording-versions").WithTags("Catalog Recordings");

        group.MapPut("/{versionId:guid}", async (
            Guid versionId,
            UpdateRecordingVersionRequest request,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new UpdateRecordingVersionCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), versionId, request.Name, request.Kind),
                        cancellationToken)));

        group.MapPost("/{versionId:guid}/set-default", async (
            Guid versionId,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new SetDefaultRecordingVersionCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), versionId),
                        cancellationToken)));

        group.MapPost("/{versionId:guid}/restore", async (
            Guid versionId,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new RestoreRecordingVersionCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), versionId),
                        cancellationToken)));

        group.MapDelete("/{versionId:guid}", async (
            Guid versionId,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new SoftDeleteRecordingVersionCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), versionId),
                        cancellationToken)));

        group = app.MapGroup("/api/catalog/recording-credits").WithTags("Catalog Recordings");

        group.MapPut("/{creditId:guid}", async (
            Guid creditId,
            UpdateRecordingCreditRequest request,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new UpdateRecordingCreditCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), creditId, request.CreditedAs, request.CreditDetail, request.DisplayOrder),
                        cancellationToken)));

        group.MapPost("/{creditId:guid}/restore", async (
            Guid creditId,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new RestoreRecordingCreditCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), creditId),
                        cancellationToken)));

        group.MapDelete("/{creditId:guid}", async (
            Guid creditId,
            RecordingCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new SoftDeleteRecordingCreditCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), creditId),
                        cancellationToken)));

        group = app.MapGroup("/api/catalog/release-formats").WithTags("Catalog Releases");

        group.MapGet("/", async (
            ReleaseQueryHandlers handlers,
            bool? includeUnpublished, bool? includeDeleted,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListReleaseFormatsQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), includeDeleted == true),
                cancellationToken)));

        group.MapPost("/", async (
            CreateReleaseFormatRequest request,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new CreateReleaseFormatCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), request.Code, request.Name, request.DisplayOrder),
                        cancellationToken),
                    successStatusCode: 201));

        group.MapPut("/{formatId:guid}", async (
            Guid formatId,
            RenameReleaseFormatRequest request,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new RenameReleaseFormatCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), formatId, request.Name),
                        cancellationToken)));

        group.MapPut("/{formatId:guid}/display-order", async (
            Guid formatId,
            SetReleaseFormatDisplayOrderRequest request,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new SetReleaseFormatDisplayOrderCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), formatId, request.DisplayOrder),
                        cancellationToken)));

        group.MapPost("/{formatId:guid}/activate", async (
            Guid formatId,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new ActivateReleaseFormatCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), formatId),
                        cancellationToken)));

        group.MapPost("/{formatId:guid}/deactivate", async (
            Guid formatId,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new DeactivateReleaseFormatCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), formatId),
                        cancellationToken)));

        group.MapPost("/{formatId:guid}/restore", async (
            Guid formatId,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new RestoreReleaseFormatCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), formatId),
                        cancellationToken)));

        group.MapDelete("/{formatId:guid}", async (
            Guid formatId,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new SoftDeleteReleaseFormatCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), formatId),
                        cancellationToken)));

        group = app.MapGroup("/api/catalog/releases").WithTags("Catalog Releases");

        group.MapGet("/", async (
            string? searchTerm, int? page, int? pageSize,
            ReleaseQueryHandlers handlers, bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new SearchReleasesQuery(
                    CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), searchTerm, page ?? 1, pageSize ?? 20),
                cancellationToken)));

        group.MapPost("/", async (
            CreateReleaseRequest request,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new CreateReleaseCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), request.EditionName, request.ReleaseDate, request.CountryCode, request.TitleIds, request.RecordLabel, request.CatalogNumber, request.Barcode),
                        cancellationToken),
                    successStatusCode: 201));

        group.MapGet("/{releaseId:guid}", async (
            Guid releaseId,
            ReleaseQueryHandlers handlers,
            bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetReleaseQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), releaseId),
                cancellationToken)));

        group.MapPut("/{releaseId:guid}", async (
            Guid releaseId,
            UpdateReleaseRequest request,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new UpdateReleaseCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), releaseId, request.EditionName, request.ReleaseDate, request.CountryCode, request.RecordLabel, request.CatalogNumber, request.Barcode),
                        cancellationToken)));

        group.MapPost("/{releaseId:guid}/publish", async (
            Guid releaseId,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new PublishReleaseCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), releaseId),
                        cancellationToken)));

        group.MapPost("/{releaseId:guid}/archive", async (
            Guid releaseId,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new ArchiveReleaseCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), releaseId),
                        cancellationToken)));

        group.MapPost("/{releaseId:guid}/republish", async (
            Guid releaseId,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new RepublishReleaseCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), releaseId),
                        cancellationToken)));

        group.MapPost("/{releaseId:guid}/restore", async (
            Guid releaseId,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new RestoreReleaseCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), releaseId),
                        cancellationToken)));

        group.MapDelete("/{releaseId:guid}", async (
            Guid releaseId,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new SoftDeleteReleaseCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), releaseId),
                        cancellationToken)));

        group.MapGet("/{releaseId:guid}/titles", async (
            Guid releaseId,
            ReleaseQueryHandlers handlers,
            bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListReleaseTitlesQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), releaseId),
                cancellationToken)));

        group.MapPost("/{releaseId:guid}/titles", async (
            Guid releaseId,
            AddReleaseTitleRequest request,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddReleaseTitleCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), releaseId, request.TitleId, request.DisplayPosition),
                        cancellationToken),
                    successStatusCode: 201));

        group.MapDelete("/{releaseId:guid}/titles/{titleId:guid}", async (
            Guid releaseId,
            Guid titleId,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new RemoveReleaseTitleCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), releaseId, titleId),
                        cancellationToken)));

        group.MapGet("/{releaseId:guid}/media", async (
            Guid releaseId,
            ReleaseQueryHandlers handlers,
            bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListReleaseMediaQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), releaseId),
                cancellationToken)));

        group.MapPost("/{releaseId:guid}/media", async (
            Guid releaseId,
            AddReleaseMediumRequest request,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddReleaseMediumCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), releaseId, request.ReleaseFormatId, request.Position, request.Identifier),
                        cancellationToken),
                    successStatusCode: 201));

        group = app.MapGroup("/api/catalog/release-media").WithTags("Catalog Releases");

        group.MapPut("/{mediumId:guid}", async (
            Guid mediumId,
            UpdateReleaseMediumRequest request,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new UpdateReleaseMediumCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), mediumId, request.ReleaseFormatId, request.Position, request.Identifier),
                        cancellationToken)));

        group.MapPost("/{mediumId:guid}/restore", async (
            Guid mediumId,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new RestoreReleaseMediumCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), mediumId),
                        cancellationToken)));

        group.MapDelete("/{mediumId:guid}", async (
            Guid mediumId,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new SoftDeleteReleaseMediumCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), mediumId),
                        cancellationToken)));

        group.MapGet("/{mediumId:guid}/tracks", async (
            Guid mediumId,
            ReleaseQueryHandlers handlers,
            bool? includeUnpublished,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListTracksQuery(CatalogEndpointSupport.ReadActor(httpContext, environment, includeUnpublished), mediumId),
                cancellationToken)));

        group.MapPost("/{mediumId:guid}/tracks", async (
            Guid mediumId,
            AddTrackRequest request,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddTrackCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), mediumId, request.TitleId, request.RecordingVersionId, request.Position, request.ArtistIds),
                        cancellationToken),
                    successStatusCode: 201));

        group = app.MapGroup("/api/catalog/tracks").WithTags("Catalog Releases");

        group.MapPut("/{trackId:guid}", async (
            Guid trackId,
            UpdateTrackRequest request,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new UpdateTrackCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), trackId, request.TitleId, request.RecordingVersionId, request.Position),
                        cancellationToken)));

        group.MapPost("/{trackId:guid}/restore", async (
            Guid trackId,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new RestoreTrackCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), trackId),
                        cancellationToken)));

        group.MapDelete("/{trackId:guid}", async (
            Guid trackId,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new SoftDeleteTrackCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), trackId),
                        cancellationToken)));

        group.MapPost("/{trackId:guid}/artists", async (
            Guid trackId,
            AddTrackArtistRequest request,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new AddTrackArtistCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), trackId, request.ArtistId, request.DisplayPosition),
                        cancellationToken),
                    successStatusCode: 201));

        group.MapDelete("/{trackId:guid}/artists/{artistId:guid}", async (
            Guid trackId,
            Guid artistId,
            ReleaseCommandHandlers handlers,
            IHostEnvironment environment,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(
                    await handlers.HandleAsync(
                        new RemoveTrackArtistCommand(CatalogEndpointSupport.DevelopmentAdmin(httpContext), trackId, artistId),
                        cancellationToken)));

    }
}
