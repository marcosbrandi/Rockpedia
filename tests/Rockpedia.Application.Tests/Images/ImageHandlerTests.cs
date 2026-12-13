using Rockpedia.Application.Common;
using Rockpedia.Application.Images;
using Rockpedia.Domain.Catalog;

namespace Rockpedia.Application.Tests.Images;

public sealed class ImageHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 13, 8, 0, 0, TimeSpan.Zero);

    // 1x1 transparent PNG.
    private static readonly byte[] PngBytes = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8Xw8AAwMCAO+ip1sAAAAASUVORK5CYII=");

    private readonly FakeImageStore _store = new();
    private readonly FakeImageStorage _storage = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly ImageCommandHandlers _commands;
    private readonly ImageQueryHandlers _queries;
    private readonly ActorContext _admin =
        ActorContext.Admin("admin-1", Guid.CreateVersion7());
    private readonly ActorContext _visitor =
        ActorContext.Visitor(Guid.CreateVersion7());
    private readonly Guid _titleId = Guid.CreateVersion7();

    public ImageHandlerTests()
    {
        _commands = new ImageCommandHandlers(
            _store, _storage, _unitOfWork, new FixedTimeProvider(Now));
        _queries = new ImageQueryHandlers(_store, _storage);
        _store.VisibleOwners.Add((ImageOwnerType.Title, _titleId));
    }

    private Task<UseCaseResult<CatalogImageResult>> UploadAsync(
        ActorContext actor, byte[] content, string? declared = "image/png",
        string? credit = null) =>
        _commands.HandleAsync(
            new UploadPrimaryImageCommand(
                actor, "title", _titleId, content, declared, credit),
            CancellationToken.None);

    [Fact]
    public async Task Upload_AdminOnly_StoresBytesAndAuditsMetadata()
    {
        var forbidden = await UploadAsync(_visitor, PngBytes);
        Assert.Equal(UseCaseStatus.Forbidden, forbidden.Status);

        var uploaded = await UploadAsync(_admin, PngBytes, credit: "Owner scan");
        Assert.True(uploaded.IsSuccess);
        Assert.Equal("image/png", uploaded.Value!.ContentType);
        Assert.Equal(1, uploaded.Value.Width);
        Assert.Equal(1, uploaded.Value.Height);
        Assert.Equal("Owner scan", uploaded.Value.CreditNote);
        Assert.Single(_storage.Blobs);
        Assert.Contains(_unitOfWork.Committed,
            entry => entry.EntityType == nameof(CatalogImage) &&
                     entry.Operation == "upload" &&
                     !entry.AfterJson!.Contains("iVBOR"));
    }

    [Fact]
    public async Task Upload_RejectsNonImageMismatchedTypeAndOversize()
    {
        var notImage = await UploadAsync(
            _admin, "plain text"u8.ToArray(), declared: "image/png");
        Assert.Equal(UseCaseStatus.ValidationFailed, notImage.Status);

        var mismatch = await UploadAsync(_admin, PngBytes, declared: "image/jpeg");
        Assert.Equal(UseCaseStatus.ValidationFailed, mismatch.Status);

        var oversize = new byte[CatalogImage.MaxSizeBytes + 1];
        PngBytes.CopyTo(oversize, 0);
        var tooBig = await UploadAsync(_admin, oversize);
        Assert.Equal(UseCaseStatus.ValidationFailed, tooBig.Status);
        Assert.Empty(_storage.Blobs);
    }

    [Fact]
    public async Task Replace_SoftDeletesPrevious_KeepsOneLive()
    {
        var first = await UploadAsync(_admin, PngBytes);
        Assert.True(first.IsSuccess);
        var second = await UploadAsync(
            _admin, PngBytes, credit: "Better scan");
        Assert.True(second.IsSuccess);
        Assert.NotEqual(first.Value!.Id, second.Value!.Id);
        Assert.Single(_store.Images, image => !image.IsDeleted);
        Assert.Contains(_unitOfWork.Committed,
            entry => entry.Operation == "replace");
    }

    [Fact]
    public async Task Query_PublicOnlyWhenOwnerPublished()
    {
        await UploadAsync(_admin, PngBytes);

        var publicRead = await _queries.HandleAsync(
            new GetPrimaryImageQuery(_visitor, "title", _titleId),
            CancellationToken.None);
        Assert.True(publicRead.IsSuccess);

        // Owner becomes unpublished: visitor loses access, Admin keeps it.
        _store.VisibleOwners.Remove((ImageOwnerType.Title, _titleId));
        _store.AdminOnlyOwners.Add((ImageOwnerType.Title, _titleId));
        var hidden = await _queries.HandleAsync(
            new GetPrimaryImageQuery(_visitor, "title", _titleId),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.NotFound, hidden.Status);
        var adminRead = await _queries.HandleContentAsync(
            new GetPrimaryImageQuery(_admin, "title", _titleId),
            CancellationToken.None);
        Assert.True(adminRead.IsSuccess);
        await using var content = adminRead.Value!.Content;
        Assert.Equal(PngBytes.Length, content.Length);
    }

    [Fact]
    public async Task CreditUpdateAndDelete()
    {
        await UploadAsync(_admin, PngBytes);
        var credited = await _commands.HandleAsync(
            new UpdateImageCreditCommand(
                _admin, "title", _titleId, "Photo: archive"),
            CancellationToken.None);
        Assert.Equal("Photo: archive", credited.Value!.CreditNote);

        var deleted = await _commands.HandleAsync(
            new DeletePrimaryImageCommand(_admin, "title", _titleId),
            CancellationToken.None);
        Assert.True(deleted.IsSuccess);
        var after = await _queries.HandleAsync(
            new GetPrimaryImageQuery(_admin, "title", _titleId),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.NotFound, after.Status);
    }

    [Fact]
    public void Inspector_DetectsJpegAndWebpDimensions()
    {
        // Minimal JPEG: SOI, APP0, SOF0 with height 480 width 640.
        byte[] jpeg =
        [
            0xFF, 0xD8,
            0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00,
            0x01, 0x01, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00,
            0xFF, 0xC0, 0x00, 0x0B, 0x08, 0x01, 0xE0, 0x02, 0x80,
            0x01, 0x01, 0x11, 0x00,
            0xFF, 0xD9,
        ];
        var inspectedJpeg = ImageContentInspector.Inspect(jpeg);
        Assert.Equal("image/jpeg", inspectedJpeg!.ContentType);
        Assert.Equal(640, inspectedJpeg.Width);
        Assert.Equal(480, inspectedJpeg.Height);

        // WebP VP8X canvas 300x200 (stored minus one).
        var webp = new byte[30];
        "RIFF"u8.CopyTo(webp);
        "WEBP"u8.CopyTo(webp.AsSpan(8));
        "VP8X"u8.CopyTo(webp.AsSpan(12));
        webp[24] = 299 & 0xFF;
        webp[25] = (299 >> 8) & 0xFF;
        webp[27] = 199 & 0xFF;
        var inspectedWebp = ImageContentInspector.Inspect(webp);
        Assert.Equal("image/webp", inspectedWebp!.ContentType);
        Assert.Equal(300, inspectedWebp.Width);
        Assert.Equal(200, inspectedWebp.Height);

        Assert.Null(ImageContentInspector.Inspect("GIF89a"u8));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeImageStore : IImageStore
    {
        public List<CatalogImage> Images { get; } = [];
        public HashSet<(ImageOwnerType, Guid)> VisibleOwners { get; } = [];
        public HashSet<(ImageOwnerType, Guid)> AdminOnlyOwners { get; } = [];

        public Task<CatalogImage?> FindLiveByOwnerAsync(
            ImageOwnerType ownerType, Guid ownerId,
            CancellationToken cancellationToken) =>
            Task.FromResult(Images.FirstOrDefault(image =>
                !image.IsDeleted && image.OwnerType == ownerType &&
                image.OwnerId == ownerId));

        public void AddImage(CatalogImage image) => Images.Add(image);

        public Task<bool> OwnerIsVisibleAsync(
            ImageOwnerType ownerType, Guid ownerId, bool isAdmin,
            CancellationToken cancellationToken) =>
            Task.FromResult(
                VisibleOwners.Contains((ownerType, ownerId)) ||
                (isAdmin && AdminOnlyOwners.Contains((ownerType, ownerId))));
    }

    private sealed class FakeImageStorage : IImageStorage
    {
        public Dictionary<string, byte[]> Blobs { get; } = [];

        public Task SaveAsync(
            string storageKey, ReadOnlyMemory<byte> content,
            CancellationToken cancellationToken)
        {
            Blobs[storageKey] = content.ToArray();
            return Task.CompletedTask;
        }

        public Task<Stream?> OpenReadAsync(
            string storageKey, CancellationToken cancellationToken) =>
            Task.FromResult<Stream?>(
                Blobs.TryGetValue(storageKey, out var bytes)
                    ? new MemoryStream(bytes)
                    : null);

        public Task DeleteAsync(
            string storageKey, CancellationToken cancellationToken)
        {
            Blobs.Remove(storageKey);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeUnitOfWork : ICatalogUnitOfWork
    {
        public List<AuditEntry> Committed { get; } = [];

        public Task CommitAsync(
            AuditEntry auditEntry, CancellationToken cancellationToken)
        {
            Committed.Add(auditEntry);
            return Task.CompletedTask;
        }

        public Task RecordFailedAttemptAsync(
            AuditEntry auditEntry, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}
