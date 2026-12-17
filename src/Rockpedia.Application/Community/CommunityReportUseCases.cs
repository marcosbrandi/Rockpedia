using System.Text.Json;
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

public sealed record RequestCommentReportReconsiderationCommand(
    ActorContext Actor, Guid ReportId, string NewEvidence);

public sealed record RequestCatalogReportReconsiderationCommand(
    ActorContext Actor, Guid ReportId, string NewEvidence);

public sealed record ListMyCommunityReportsQuery(ActorContext Actor);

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
    Task<IReadOnlyList<CommentReport>> ListCommentReportsForReporterAsync(
        Guid reporterUserId, CancellationToken cancellationToken);
    Task<IReadOnlyList<CatalogInformationReport>> ListCatalogReportsForReporterAsync(
        Guid reporterUserId, CancellationToken cancellationToken);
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

        var reporter = await communityStore.FindUserByIdAsync(reporterId, cancellationToken);
        if (reporter is null)
            return UseCaseResult<MyCatalogInformationReportResult>.Forbidden("Local user not found.");

        if (!await reportStore.IsReportableCatalogTargetAsync(
            command.TargetType, command.TargetId, cancellationToken))
            return UseCaseResult<MyCatalogInformationReportResult>.NotFound(
                "Catalog record not found or not published.");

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
    public async Task<UseCaseResult<ListMyCommunityReportsResult>> HandleAsync(
        ListMyCommunityReportsQuery query, CancellationToken cancellationToken)
    {
        if (query.Actor.LocalUserId is not { } reporterId)
            return UseCaseResult<ListMyCommunityReportsResult>.Forbidden(
                "Only a logged-in user can view their reports.");

        var comments = await reportStore.ListCommentReportsForReporterAsync(reporterId, cancellationToken);
        var catalog = await reportStore.ListCatalogReportsForReporterAsync(reporterId, cancellationToken);
        return UseCaseResult<ListMyCommunityReportsResult>.Success(new(
            comments.Select(MyCommentReportResult.From).ToArray(),
            catalog.Select(MyCatalogInformationReportResult.From).ToArray()));
    }
}

public sealed record ListMyCommunityReportsResult(
    IReadOnlyList<MyCommentReportResult> CommentReports,
    IReadOnlyList<MyCatalogInformationReportResult> CatalogReports);
