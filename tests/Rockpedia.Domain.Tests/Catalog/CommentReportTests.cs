using Rockpedia.Domain.Common;
using Rockpedia.Domain.Community;

namespace Rockpedia.Domain.Tests.Catalog;

public sealed class CommentReportTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_TrimsExplanationAndStartsSubmitted()
    {
        var report = CommentReport.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(),
            CommentReportReason.SpamOrAdvertising, "  repeated spam  ", Now);

        Assert.Equal(CommentReportStatus.Submitted, report.Status);
        Assert.Equal("repeated spam", report.Explanation);
        Assert.Null(report.ModerationActionId);
    }

    [Fact]
    public void ActionTaken_RequiresAnExplicitModerationActionAndSummary()
    {
        var report = CreateReport();

        Assert.Throws<DomainException>(() =>
            report.ResolveActionTaken(Guid.Empty, "Action applied.", Now));
        Assert.Throws<DomainException>(() =>
            report.ResolveActionTaken(Guid.CreateVersion7(), " ", Now));

        var actionId = Guid.CreateVersion7();
        report.ResolveActionTaken(actionId, "Comment hidden after review.", Now);

        Assert.Equal(CommentReportStatus.ActionTaken, report.Status);
        Assert.Equal(actionId, report.ModerationActionId);
        Assert.Equal("Comment hidden after review.", report.ResolutionSummary);
        Assert.Throws<DomainException>(() => report.ResolveNoAction("Late change.", Now));
    }

    [Fact]
    public void Duplicate_MustLinkToAnotherReport()
    {
        var report = CreateReport();
        Assert.Throws<DomainException>(() => report.MarkDuplicate(report.Id, Now));

        var primary = Guid.CreateVersion7();
        report.MarkDuplicate(primary, Now);
        Assert.Equal(CommentReportStatus.Duplicate, report.Status);
        Assert.Equal(primary, report.DuplicateOfReportId);
    }

    [Fact]
    public void Reconsideration_IsAllowedOnlyOnceAndRequiresNewEvidence()
    {
        var report = CreateReport();
        report.ResolveNoAction("No policy violation found.", Now);

        Assert.Throws<DomainException>(() => report.RequestReconsideration(" ", Now));
        report.RequestReconsideration("New source and timestamp evidence.", Now);
        Assert.Equal("New source and timestamp evidence.", report.ReconsiderationEvidence);
        Assert.Equal(CommentReportStatus.Submitted, report.Status);
        Assert.Throws<DomainException>(() =>
            report.RequestReconsideration("Another attempt.", Now.AddHours(1)));
    }

    [Fact]
    public void Explanation_EnforcesTwoThousandCharacterLimit()
    {
        Assert.Throws<DomainException>(() => CommentReport.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(),
            CommentReportReason.Other, new string('x', 2001), Now));
    }

    [Fact]
    public void ModerationAction_RetainsActorReasonAndTimestamp()
    {
        var commentId = Guid.CreateVersion7();
        var action = CommentModerationAction.Create(
            commentId, CommentModerationActionType.Remove,
            CommentModerationReason.HarassmentOrAbuse,
            "admin:42", "  Repeated targeted abuse.  ", Now);

        Assert.Equal(commentId, action.CommentId);
        Assert.Equal(CommentModerationActionType.Remove, action.Action);
        Assert.Equal(CommentModerationReason.HarassmentOrAbuse, action.Reason);
        Assert.Equal("admin:42", action.ActorId);
        Assert.Equal("Repeated targeted abuse.", action.ReasonDetails);
        Assert.Equal(Now, action.CreatedAt);
    }

    private static CommentReport CreateReport() => CommentReport.Create(
        Guid.CreateVersion7(), Guid.CreateVersion7(),
        CommentReportReason.HarassmentOrAbuse, null, Now);
}
