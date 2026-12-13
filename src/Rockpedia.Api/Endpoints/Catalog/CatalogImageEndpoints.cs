using Microsoft.AspNetCore.Mvc;
using Rockpedia.Application.Images;
using Rockpedia.Domain.Catalog;

namespace Rockpedia.Api.Endpoints.Catalog;

public sealed record UpdateImageCreditRequest(string? CreditNote);
public sealed record UpdateGalleryImageRequest(
    string? Caption, string? CreditNote);
public sealed record ReorderGalleryRequest(IReadOnlyList<Guid>? ImageIds);

/// <summary>
/// Primary image endpoints (owner-approved design, 2026-12-13): one
/// image per Title (cover), Artist (photo) and Person (photo). Bytes are
/// public only while the owner record is Published;
/// <c>includeUnpublished=true</c> in Development reads as the development
/// Admin, ignored elsewhere (fail closed). Upload/replace, credit update
/// and delete are Development-only writes, 404 elsewhere until
/// Auth-Gateway authentication lands. Responses carry a strong ETag
/// (content hash) so browsers revalidate instead of serving a replaced
/// image from cache.
/// </summary>
public static class CatalogImageEndpoints
{
    public static void MapCatalogImageEndpoints(this WebApplication app)
    {
        var images = app.MapGroup("/api/catalog/images")
            .WithTags("Catalog Images");

        images.MapGet("/{ownerType}/{ownerId:guid}", async (
            string ownerType, Guid ownerId, ImageQueryHandlers handlers,
            bool? includeUnpublished, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
        {
            var actor = CatalogEndpointSupport.ReadActor(
                httpContext, environment, includeUnpublished);
            var result = await handlers.HandleAsync(
                new GetPrimaryImageQuery(actor, ownerType, ownerId),
                cancellationToken);
            if (!result.IsSuccess)
            {
                return CatalogEndpointSupport.ToHttpResult(result);
            }

            var metadata = result.Value!;
            var isAdminRead = actor.IsAdmin;
            httpContext.Response.Headers.ETag = metadata.ETag;
            httpContext.Response.Headers.CacheControl = isAdminRead
                ? "private, no-store"
                : "public, max-age=3600, must-revalidate";
            if (httpContext.Request.Headers.IfNoneMatch
                    .Any(value => value == metadata.ETag))
            {
                return Results.StatusCode(StatusCodes.Status304NotModified);
            }

            var content = await handlers.HandleContentAsync(
                new GetPrimaryImageQuery(actor, ownerType, ownerId),
                cancellationToken);
            return content.IsSuccess
                ? Results.Stream(
                    content.Value!.Content, metadata.ContentType,
                    enableRangeProcessing: false)
                : CatalogEndpointSupport.ToHttpResult(content);
        });

        images.MapGet("/{ownerType}/{ownerId:guid}/metadata", async (
            string ownerType, Guid ownerId, ImageQueryHandlers handlers,
            bool? includeUnpublished, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new GetPrimaryImageQuery(
                    CatalogEndpointSupport.ReadActor(
                        httpContext, environment, includeUnpublished),
                    ownerType, ownerId),
                cancellationToken)));

        images.MapPost("/{ownerType}/{ownerId:guid}", async (
            string ownerType, Guid ownerId, IFormFile file,
            [FromForm] string? creditNote, ImageCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            if (!CatalogEndpointSupport.WritesAllowed(environment))
            {
                return Results.NotFound();
            }

            if (file.Length > CatalogImage.MaxSizeBytes)
            {
                return Results.Problem(
                    detail: $"Image must be at most " +
                            $"{CatalogImage.MaxSizeBytes / (1024 * 1024)} MB.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer, cancellationToken);
            return CatalogEndpointSupport.ToHttpResult(
                await handlers.HandleAsync(
                    new UploadPrimaryImageCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        ownerType, ownerId, buffer.ToArray(),
                        file.ContentType, creditNote),
                    cancellationToken),
                successStatusCode: 201);
        }).DisableAntiforgery();

        images.MapPut("/{ownerType}/{ownerId:guid}/credit", async (
            string ownerType, Guid ownerId, UpdateImageCreditRequest request,
            ImageCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new UpdateImageCreditCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        ownerType, ownerId, request.CreditNote),
                    cancellationToken)));

        images.MapDelete("/{ownerType}/{ownerId:guid}", async (
            string ownerType, Guid ownerId, ImageCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new DeletePrimaryImageCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        ownerType, ownerId),
                    cancellationToken)));
        images.MapGet("/{ownerType}/{ownerId:guid}/gallery", async (
            string ownerType, Guid ownerId, ImageQueryHandlers handlers,
            bool? includeUnpublished, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
            CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                new ListGalleryQuery(
                    CatalogEndpointSupport.ReadActor(
                        httpContext, environment, includeUnpublished),
                    ownerType, ownerId),
                cancellationToken)));

        images.MapGet(
            "/{ownerType}/{ownerId:guid}/gallery/{imageId:guid}/content",
            async (
                string ownerType, Guid ownerId, Guid imageId,
                ImageQueryHandlers handlers, bool? includeUnpublished,
                IHostEnvironment environment, HttpContext httpContext,
                CancellationToken cancellationToken) =>
            {
                var actor = CatalogEndpointSupport.ReadActor(
                    httpContext, environment, includeUnpublished);
                var content = await handlers.HandleContentAsync(
                    new GetGalleryImageContentQuery(
                        actor, ownerType, ownerId, imageId),
                    cancellationToken);
                if (!content.IsSuccess)
                {
                    return CatalogEndpointSupport.ToHttpResult(content);
                }

                var metadata = content.Value!.Metadata;
                httpContext.Response.Headers.ETag = metadata.ETag;
                httpContext.Response.Headers.CacheControl = actor.IsAdmin
                    ? "private, no-store"
                    : "public, max-age=3600, must-revalidate";
                if (httpContext.Request.Headers.IfNoneMatch
                        .Any(value => value == metadata.ETag))
                {
                    await content.Value.Content.DisposeAsync();
                    return Results.StatusCode(
                        StatusCodes.Status304NotModified);
                }

                return Results.Stream(
                    content.Value.Content, metadata.ContentType,
                    enableRangeProcessing: false);
            });

        images.MapPost("/{ownerType}/{ownerId:guid}/gallery", async (
            string ownerType, Guid ownerId, IFormFile file,
            [FromForm] string? caption, [FromForm] string? creditNote,
            ImageCommandHandlers handlers, IHostEnvironment environment,
            HttpContext httpContext, CancellationToken cancellationToken) =>
        {
            if (!CatalogEndpointSupport.WritesAllowed(environment))
            {
                return Results.NotFound();
            }

            if (file.Length > CatalogImage.MaxSizeBytes)
            {
                return Results.Problem(
                    detail: $"Image must be at most " +
                            $"{CatalogImage.MaxSizeBytes / (1024 * 1024)} MB.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer, cancellationToken);
            return CatalogEndpointSupport.ToHttpResult(
                await handlers.HandleAsync(
                    new AddGalleryImageCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        ownerType, ownerId, buffer.ToArray(),
                        file.ContentType, caption, creditNote),
                    cancellationToken),
                successStatusCode: 201);
        }).DisableAntiforgery();

        images.MapPut(
            "/{ownerType}/{ownerId:guid}/gallery/{imageId:guid}", async (
                string ownerType, Guid ownerId, Guid imageId,
                UpdateGalleryImageRequest request,
                ImageCommandHandlers handlers, IHostEnvironment environment,
                HttpContext httpContext,
                CancellationToken cancellationToken) =>
                !CatalogEndpointSupport.WritesAllowed(environment)
                    ? Results.NotFound()
                    : CatalogEndpointSupport.ToHttpResult(
                        await handlers.HandleAsync(
                            new UpdateGalleryImageCommand(
                                CatalogEndpointSupport.DevelopmentAdmin(
                                    httpContext),
                                ownerType, ownerId, imageId, request.Caption,
                                request.CreditNote),
                            cancellationToken)));

        images.MapPut("/{ownerType}/{ownerId:guid}/gallery/order", async (
            string ownerType, Guid ownerId,
            ReorderGalleryRequest request, ImageCommandHandlers handlers,
            IHostEnvironment environment, HttpContext httpContext,
            CancellationToken cancellationToken) =>
            !CatalogEndpointSupport.WritesAllowed(environment)
                ? Results.NotFound()
                : CatalogEndpointSupport.ToHttpResult(await handlers.HandleAsync(
                    new ReorderGalleryCommand(
                        CatalogEndpointSupport.DevelopmentAdmin(httpContext),
                        ownerType, ownerId, request.ImageIds ?? []),
                    cancellationToken)));

        images.MapPost(
            "/{ownerType}/{ownerId:guid}/gallery/{imageId:guid}/primary",
            async (
                string ownerType, Guid ownerId, Guid imageId,
                ImageCommandHandlers handlers, IHostEnvironment environment,
                HttpContext httpContext,
                CancellationToken cancellationToken) =>
                !CatalogEndpointSupport.WritesAllowed(environment)
                    ? Results.NotFound()
                    : CatalogEndpointSupport.ToHttpResult(
                        await handlers.HandleAsync(
                            new SetPrimaryImageCommand(
                                CatalogEndpointSupport.DevelopmentAdmin(
                                    httpContext),
                                ownerType, ownerId, imageId),
                            cancellationToken)));

        images.MapDelete(
            "/{ownerType}/{ownerId:guid}/gallery/{imageId:guid}", async (
                string ownerType, Guid ownerId, Guid imageId,
                ImageCommandHandlers handlers, IHostEnvironment environment,
                HttpContext httpContext,
                CancellationToken cancellationToken) =>
                !CatalogEndpointSupport.WritesAllowed(environment)
                    ? Results.NotFound()
                    : CatalogEndpointSupport.ToHttpResult(
                        await handlers.HandleAsync(
                            new DeleteGalleryImageCommand(
                                CatalogEndpointSupport.DevelopmentAdmin(
                                    httpContext),
                                ownerType, ownerId, imageId),
                            cancellationToken)));

    }
}
