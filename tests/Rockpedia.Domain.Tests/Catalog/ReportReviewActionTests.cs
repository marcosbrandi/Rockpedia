using Rockpedia.Domain.Common;
using Rockpedia.Domain.Community;

namespace Rockpedia.Domain.Tests.Catalog;

public sealed class ReportReviewActionTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CommentReviewAction_RecordsTypedTransitionAndSeparatesPrivateNote()
    {
        var reportId = Guid.CreateVersion7();
        var action = CommentReportReviewAction.Create(
            reportId, CommentReportStatus.Submitted,
            CommentReportStatus.UnderReview, "admin:42",
            null, "  private note  ", Now);

        Assert.Equal(reportId, action.ReportId);
        Assert.Equal(CommentReportStatus.Submitted, action.FromStatus);
        Assert.Equal(CommentReportStatus.UnderReview, action.ToStatus);
        Assert.Equal("admin:42", action.ActorId);
        Assert.Equal("private note", action.InternalNote);
        Assert.Null(action.ResolutionSummary);
        Assert.Equal(Now, action.CreatedAt);
    }

    [Fact]
    public void CommentReviewAction_RejectsInvalidOrUnresolvedOutcomes()
    {
        var reportId = Guid.CreateVersion7();

        Assert.Throws<DomainException>(() => CommentReportReviewAction.Create(
            reportId, CommentReportStatus.ActionTaken,
            CommentReportStatus.Closed, "admin:42", null, null, Now));
        Assert.Throws<DomainException>(() => CommentReportReviewAction.Create(
            reportId, CommentReportStatus.Submitted,
            CommentReportStatus.ActionTaken, "admin:42", null, null, Now));
        Assert.Throws<DomainException>(() => CommentReportReviewAction.Create(
            reportId, CommentReportStatus.Submitted,
            CommentReportStatus.Submitted, "admin:42", null, null, Now));
        Assert.Throws<DomainException>(() => CommentReportReviewAction.Create(
            reportId, CommentReportStatus.Submitted,
            CommentReportStatus.UnderReview, new string('a', 201), null, null, Now));
    }

    [Fact]
    public void CatalogReviewAction_RequiresAcceptanceBeforeCorrection()
    {
        var reportId = Guid.CreateVersion7();

        Assert.Throws<DomainException>(() => CatalogInformationReportReviewAction.Create(
            reportId, CatalogInformationReportStatus.UnderReview,
            CatalogInformationReportStatus.Corrected,
            "admin:42", "Correction saved.", null, Now));

        var accepted = CatalogInformationReportReviewAction.Create(
            reportId, CatalogInformationReportStatus.UnderReview,
            CatalogInformationReportStatus.AcceptedForCorrection,
            "admin:42", "Verified; correction is warranted.",
            "Internal review note.", Now);
        var corrected = CatalogInformationReportReviewAction.Create(
            reportId, CatalogInformationReportStatus.AcceptedForCorrection,
            CatalogInformationReportStatus.Corrected,
            "admin:42", "The separate catalog edit was completed.",
            null, Now.AddMinutes(5));

        Assert.Equal(CatalogInformationReportStatus.AcceptedForCorrection, accepted.ToStatus);
        Assert.Equal("Internal review note.", accepted.InternalNote);
        Assert.Equal(CatalogInformationReportStatus.Corrected, corrected.ToStatus);
    }

    [Fact]
    public void CatalogReviewAction_RejectsTransitionsOutOfTerminalStates()
    {
        Assert.Throws<DomainException>(() => CatalogInformationReportReviewAction.Create(
            Guid.CreateVersion7(), CatalogInformationReportStatus.NotSubstantiated,
            CatalogInformationReportStatus.UnderReview,
            "admin:42", null, null, Now));
    }
}
