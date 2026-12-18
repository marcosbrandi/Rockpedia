using System.Text.Json;
using System.Globalization;
using System.Text;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Community;

namespace Rockpedia.Application.Community;

public sealed record SubmitCommentReportCommand(
    ActorContext Actor, Guid CommentId, CommentReportReason Reason, string? Explanation);

public sealed record SubmitCatalogInformationReportCommand(
    ActorContext Actor, CatalogReportTargetType TargetType, Guid TargetId,
    CatalogInformationReportReason Reason, string? FieldKey, string Explanation,
    string? SuggestedCorrection, string? Details);

internal static class CatalogReportFieldKeys
{
    private static readonly IReadOnlyDictionary<CatalogReportTargetType, HashSet<string>> Allowed =
        new Dictionary<CatalogReportTargetType, HashSet<string>>
        {
            [CatalogReportTargetType.Artist] = Set("Name", "OriginCountryCode", "OriginCity", "FormedDate", "EndedDate", "Biography"),
            [CatalogReportTargetType.Person] = Set("BirthName", "ArtistId", "BirthDate", "BirthPlace", "DeathDate", "DeathPlace", "Biography"),
            [CatalogReportTargetType.Title] = Set("ArtistId", "TitleTypeId", "LineUpId", "Name", "OriginalReleaseDate", "Description"),
            [CatalogReportTargetType.Song] = Set("Name", "Description"),
            [CatalogReportTargetType.LineUp] = Set("ArtistId", "Name", "Differentiator", "StartDate", "EndDate"),
            [CatalogReportTargetType.LineUpMember] = Set("LineUpId", "PersonId", "StartDate", "EndDate"),
            [CatalogReportTargetType.TitleCredit] = Set("TitleId", "PersonId", "RoleId", "CreditedAs", "CreditDetail", "DisplayOrder"),
            [CatalogReportTargetType.SongCredit] = Set("SongId", "PersonId", "RoleId", "CreditedAs", "CreditDetail", "DisplayOrder"),
            [CatalogReportTargetType.Release] = Set("EditionName", "ReleaseDate", "CountryCode", "RecordLabel", "CatalogNumber", "Barcode"),
            [CatalogReportTargetType.ReleaseMedium] = Set("ReleaseId", "ReleaseFormatId", "Position", "Identifier"),
            [CatalogReportTargetType.Track] = Set("ReleaseMediumId", "ReleaseId", "TitleId", "RecordingVersionId", "Position"),
            [CatalogReportTargetType.Recording] = Set("SongId", "DisplayName", "RecordingDate", "RecordingLocation"),
            [CatalogReportTargetType.RecordingVersion] = Set("RecordingId", "Name", "Kind", "IsDefault"),
        };

    public static bool IsAllowed(CatalogReportTargetType targetType, string? fieldKey) =>
        string.IsNullOrWhiteSpace(fieldKey) ||
        (Allowed.TryGetValue(targetType, out var fields) && fields.Contains(fieldKey.Trim()));

    internal static IEnumerable<(CatalogReportTargetType TargetType, string FieldKey)> EnumerateAllowed() =>
        Allowed.SelectMany(entry => entry.Value.Select(field => (entry.Key, field)));

    private static HashSet<string> Set(params string[] values) =>
        new(values, StringComparer.OrdinalIgnoreCase);
}

public sealed record RequestCommentReportReconsiderationCommand(
    ActorContext Actor, Guid ReportId, string NewEvidence);

public sealed record RequestCatalogReportReconsiderationCommand(
    ActorContext Actor, Guid ReportId, string NewEvidence);

public sealed record ListMyCommunityReportsQuery(
    ActorContext Actor, string? CommentCursor = null, string? CatalogCursor = null);

public sealed record MyCommentReportResult(
    Guid Id, Guid CommentId, string Reason, string? Explanation, string Status,
    string? ResolutionSummary, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? ReconsiderationRequestedAt, string? ReconsiderationEvidence)
{
    public static MyCommentReportResult From(CommentReport report) => new(
        report.Id, report.CommentId, report.Reason.ToString(), report.Explanation,
        report.Status.ToStorageValue(), report.ResolutionSummary, report.CreatedAt,
        report.UpdatedAt, report.ReconsiderationRequestedAt, report.ReconsiderationEvidence);
}

public sealed record MyCatalogInformationReportResult(
    Guid Id, string TargetType, Guid TargetId, string Reason, string? FieldKey,
    string Explanation, string? SuggestedCorrection, string? Details, string Status,
    string? ResolutionSummary, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? ReconsiderationRequestedAt, string? ReconsiderationEvidence)
{
    public static MyCatalogInformationReportResult From(CatalogInformationReport report) => new(
        report.Id, report.TargetType.ToString(), report.TargetId, report.Reason.ToString(),
        report.FieldKey, report.Explanation, report.SuggestedCorrection, report.Details,
        report.Status.ToStorageValue(), report.ResolutionSummary, report.CreatedAt,
        report.UpdatedAt, report.ReconsiderationRequestedAt, report.ReconsiderationEvidence);
}

/// <summary>
/// Persistence port for private community reports. It intentionally exposes
/// reporter-scoped reads and never returns administrator-only review notes.
/// </summary>
public interface ICommunityReportStore
{
    Task<bool> ReporterExistsAsync(Guid reporterUserId, CancellationToken cancellationToken);
    Task<Comment?> FindReportableCommentAsync(Guid commentId, CancellationToken cancellationToken);
    Task<bool> IsReportableCatalogTargetAsync(
        CatalogReportTargetType targetType, Guid targetId, CancellationToken cancellationToken);
    void AddCommentReport(CommentReport report);
    void AddCatalogInformationReport(CatalogInformationReport report);
    Task<CommentReport?> FindCommentReportForReporterAsync(
        Guid reportId, Guid reporterUserId, CancellationToken cancellationToken);
    Task<CatalogInformationReport?> FindCatalogReportForReporterAsync(
        Guid reportId, Guid reporterUserId, CancellationToken cancellationToken);
    Task<CommunityReportPageRows<CommentReport>> ListCommentReportsForReporterPageAsync(
        Guid reporterUserId, DateTimeOffset? cursorCreatedAt, Guid? cursorId,
        int pageSize, CancellationToken cancellationToken);
    Task<CommunityReportPageRows<CatalogInformationReport>> ListCatalogReportsForReporterPageAsync(
        Guid reporterUserId, DateTimeOffset? cursorCreatedAt, Guid? cursorId,
        int pageSize, CancellationToken cancellationToken);
}

public sealed class CommunityReportCommandHandlers(
    ICommunityReportStore reportStore,
    ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<UseCaseResult<MyCommentReportResult>> HandleAsync(
        SubmitCommentReportCommand command, CancellationToken cancellationToken)
    {
        if (command.Actor.LocalUserId is not { } reporterId)
            return UseCaseResult<MyCommentReportResult>.Forbidden("Only a logged-in user can report a comment.");

        if (!await reportStore.ReporterExistsAsync(reporterId, cancellationToken))
            return UseCaseResult<MyCommentReportResult>.Forbidden("Local user not found.");

        var comment = await reportStore.FindReportableCommentAsync(
            command.CommentId, cancellationToken);
        if (comment is null || comment.ModerationState != CommentModerationState.Visible)
            return UseCaseResult<MyCommentReportResult>.NotFound("Comment not found.");

        CommentReport report;
        try
        {
            report = CommentReport.Create(
                reporterId, comment.Id, command.Reason, command.Explanation,
                timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<MyCommentReportResult>.ValidationFailed(exception.Message);
        }

        reportStore.AddCommentReport(report);
        var now = timeProvider.GetUtcNow();
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(CommentReport), report.Id, "submit",
            null, JsonSerializer.Serialize(new
            {
                id = report.Id, reporterUserId = report.ReporterUserId,
                commentId = report.CommentId, reason = report.Reason.ToString(),
                status = report.Status.ToStorageValue(),
                explanationLength = report.Explanation?.Length ?? 0,
            }),
            () => MyCommentReportResult.From(report), cancellationToken);
    }

    public async Task<UseCaseResult<MyCatalogInformationReportResult>> HandleAsync(
        SubmitCatalogInformationReportCommand command, CancellationToken cancellationToken)
    {
        if (command.Actor.LocalUserId is not { } reporterId)
            return UseCaseResult<MyCatalogInformationReportResult>.Forbidden(
                "Only a logged-in user can report catalog information.");

        if (!await reportStore.ReporterExistsAsync(reporterId, cancellationToken))
            return UseCaseResult<MyCatalogInformationReportResult>.Forbidden("Local user not found.");

        if (!await reportStore.IsReportableCatalogTargetAsync(
            command.TargetType, command.TargetId, cancellationToken))
            return UseCaseResult<MyCatalogInformationReportResult>.NotFound(
                "Catalog record not found or not published.");

        if (!CatalogReportFieldKeys.IsAllowed(command.TargetType, command.FieldKey))
            return UseCaseResult<MyCatalogInformationReportResult>.ValidationFailed(
                "FieldKey is not valid for the selected catalog target type.");

        CatalogInformationReport report;
        try
        {
            report = CatalogInformationReport.Create(
                reporterId, command.TargetType, command.TargetId, command.Reason,
                command.FieldKey, command.Explanation, command.SuggestedCorrection,
                command.Details, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return UseCaseResult<MyCatalogInformationReportResult>.ValidationFailed(exception.Message);
        }

        reportStore.AddCatalogInformationReport(report);
        var now = timeProvider.GetUtcNow();
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(CatalogInformationReport), report.Id, "submit",
            null, JsonSerializer.Serialize(new
            {
                id = report.Id, reporterUserId = report.ReporterUserId,
                targetType = report.TargetType.ToString(), targetId = report.TargetId,
                reason = report.Reason.ToString(), status = report.Status.ToStorageValue(),
                explanationLength = report.Explanation.Length,
                suggestedCorrectionLength = report.SuggestedCorrection?.Length ?? 0,
                detailsLength = report.Details?.Length ?? 0,
            }),
            () => MyCatalogInformationReportResult.From(report), cancellationToken);
    }

    public async Task<UseCaseResult<MyCommentReportResult>> HandleAsync(
        RequestCommentReportReconsiderationCommand command, CancellationToken cancellationToken)
    {
        if (command.Actor.LocalUserId is not { } reporterId)
            return UseCaseResult<MyCommentReportResult>.Forbidden("Only a logged-in user can request reconsideration.");

        var report = await reportStore.FindCommentReportForReporterAsync(
            command.ReportId, reporterId, cancellationToken);
        if (report is null)
            return UseCaseResult<MyCommentReportResult>.NotFound("Report not found.");

        var beforeJson = JsonSerializer.Serialize(new
        {
            id = report.Id, status = report.Status.ToStorageValue(),
            reconsiderationRequestedAt = report.ReconsiderationRequestedAt,
        });
        try { report.RequestReconsideration(command.NewEvidence, timeProvider.GetUtcNow()); }
        catch (DomainException exception)
        {
            return UseCaseResult<MyCommentReportResult>.ValidationFailed(exception.Message);
        }

        var now = timeProvider.GetUtcNow();
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(CommentReport), report.Id,
            "request_reconsideration", beforeJson, JsonSerializer.Serialize(new
            {
                id = report.Id, status = report.Status.ToStorageValue(),
                reconsiderationRequestedAt = report.ReconsiderationRequestedAt,
                evidenceLength = report.ReconsiderationEvidence?.Length ?? 0,
            }),
            () => MyCommentReportResult.From(report), cancellationToken);
    }

    public async Task<UseCaseResult<MyCatalogInformationReportResult>> HandleAsync(
        RequestCatalogReportReconsiderationCommand command, CancellationToken cancellationToken)
    {
        if (command.Actor.LocalUserId is not { } reporterId)
            return UseCaseResult<MyCatalogInformationReportResult>.Forbidden("Only a logged-in user can request reconsideration.");

        var report = await reportStore.FindCatalogReportForReporterAsync(
            command.ReportId, reporterId, cancellationToken);
        if (report is null)
            return UseCaseResult<MyCatalogInformationReportResult>.NotFound("Report not found.");

        var beforeJson = JsonSerializer.Serialize(new
        {
            id = report.Id, status = report.Status.ToStorageValue(),
            reconsiderationRequestedAt = report.ReconsiderationRequestedAt,
        });
        try { report.RequestReconsideration(command.NewEvidence, timeProvider.GetUtcNow()); }
        catch (DomainException exception)
        {
            return UseCaseResult<MyCatalogInformationReportResult>.ValidationFailed(exception.Message);
        }

        var now = timeProvider.GetUtcNow();
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(CatalogInformationReport), report.Id,
            "request_reconsideration", beforeJson, JsonSerializer.Serialize(new
            {
                id = report.Id, status = report.Status.ToStorageValue(),
                reconsiderationRequestedAt = report.ReconsiderationRequestedAt,
                evidenceLength = report.ReconsiderationEvidence?.Length ?? 0,
            }),
            () => MyCatalogInformationReportResult.From(report), cancellationToken);
    }
}

public sealed class CommunityReportQueryHandlers(ICommunityReportStore reportStore)
{
    private static string EncodeReporterCursor(
        string kind, Guid reporterId, DateTimeOffset createdAt, Guid id)
    {
        var payload = $"v1|{kind}|{reporterId:D}|{createdAt.UtcTicks.ToString(CultureInfo.InvariantCulture)}|{id:D}";
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(payload))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static bool TryDecodeReporterCursor(
        string? cursor, string kind, Guid reporterId,
        out DateTimeOffset? createdAt, out Guid? id)
    {
        createdAt = null;
        id = null;
        if (string.IsNullOrWhiteSpace(cursor)) return true;
        try
        {
            var normalized = cursor.Replace('-', '+').Replace('_', '/');
            normalized = normalized.PadRight(
                normalized.Length + (4 - normalized.Length % 4) % 4, '=');
            var parts = Encoding.UTF8.GetString(Convert.FromBase64String(normalized)).Split('|');
            if (parts.Length != 5 || parts[0] != "v1" || parts[1] != kind ||
                !Guid.TryParse(parts[2], out var cursorReporter) ||
                cursorReporter != reporterId ||
                !long.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks) ||
                ticks < DateTimeOffset.MinValue.UtcTicks || ticks > DateTimeOffset.MaxValue.UtcTicks ||
                !Guid.TryParse(parts[4], out var cursorId))
                return false;
            createdAt = new DateTimeOffset(ticks, TimeSpan.Zero);
            id = cursorId;
            return true;
        }
        catch (FormatException) { return false; }
        catch (ArgumentException) { return false; }
    }

    public async Task<UseCaseResult<ListMyCommunityReportsResult>> HandleAsync(
        ListMyCommunityReportsQuery query, CancellationToken cancellationToken)
    {
        if (query.Actor.LocalUserId is not { } reporterId)
            return UseCaseResult<ListMyCommunityReportsResult>.Forbidden(
                "Only a logged-in user can view their reports.");

        const int pageSize = 20;
        if (!TryDecodeReporterCursor(query.CommentCursor, "comment", reporterId,
                out var commentCreatedAt, out var commentId) ||
            !TryDecodeReporterCursor(query.CatalogCursor, "catalog", reporterId,
                out var catalogCreatedAt, out var catalogId))
            return UseCaseResult<ListMyCommunityReportsResult>.ValidationFailed(
                "A report cursor is invalid for this user or report type.");

        var comments = await reportStore.ListCommentReportsForReporterPageAsync(
            reporterId, commentCreatedAt, commentId, pageSize, cancellationToken);
        var catalog = await reportStore.ListCatalogReportsForReporterPageAsync(
            reporterId, catalogCreatedAt, catalogId, pageSize, cancellationToken);
        return UseCaseResult<ListMyCommunityReportsResult>.Success(new(
            comments.Items.Select(MyCommentReportResult.From).ToArray(),
            comments.HasMore && comments.Items.Count > 0
                ? EncodeReporterCursor("comment", reporterId,
                    comments.Items[^1].CreatedAt, comments.Items[^1].Id) : null,
            comments.HasMore,
            catalog.Items.Select(MyCatalogInformationReportResult.From).ToArray(),
            catalog.HasMore && catalog.Items.Count > 0
                ? EncodeReporterCursor("catalog", reporterId,
                    catalog.Items[^1].CreatedAt, catalog.Items[^1].Id) : null,
            catalog.HasMore));
    }
}

public sealed record CommunityReportPageRows<T>(IReadOnlyList<T> Items, bool HasMore);

public sealed record ListMyCommunityReportsResult(
    IReadOnlyList<MyCommentReportResult> CommentReports,
    string? NextCommentCursor,
    bool HasMoreCommentReports,
    IReadOnlyList<MyCatalogInformationReportResult> CatalogReports,
    string? NextCatalogCursor,
    bool HasMoreCatalogReports);
