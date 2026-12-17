using Rockpedia.Domain.Common;
using Rockpedia.Domain.Community;

namespace Rockpedia.Domain.Tests.Catalog;

public sealed class CatalogInformationReportTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(CatalogReportTargetType.Artist)]
    [InlineData(CatalogReportTargetType.Person)]
    [InlineData(CatalogReportTargetType.Title)]
    [InlineData(CatalogReportTargetType.Song)]
    [InlineData(CatalogReportTargetType.LineUp)]
    [InlineData(CatalogReportTargetType.LineUpMember)]
    [InlineData(CatalogReportTargetType.TitleCredit)]
    [InlineData(CatalogReportTargetType.SongCredit)]
    [InlineData(CatalogReportTargetType.Release)]
    [InlineData(CatalogReportTargetType.ReleaseMedium)]
    [InlineData(CatalogReportTargetType.Track)]
    [InlineData(CatalogReportTargetType.Recording)]
    [InlineData(CatalogReportTargetType.RecordingVersion)]
    public void Create_SetsExactlyOneTypedTarget(CatalogReportTargetType targetType)
    {
        var targetId = Guid.CreateVersion7();
        var report = Create(targetType, targetId);

        Assert.Equal(targetType, report.TargetType);
        Assert.Equal(targetId, report.TargetId);
        Assert.Single(new Guid?[]
        {
            report.ArtistId, report.PersonId, report.TitleId, report.SongId,
            report.LineUpId, report.LineUpMemberId, report.TitleCreditId,
            report.SongCreditId, report.ReleaseId, report.ReleaseMediumId,
            report.TrackId, report.RecordingId, report.RecordingVersionId,
        }.Where(id => id is not null));
    }

    [Fact]
    public void Corrected_RequiresAcceptedReportAndCompletedCatalogAuditEvent()
    {
        var report = Create(CatalogReportTargetType.Title, Guid.CreateVersion7());
        Assert.Throws<DomainException>(() =>
            report.MarkCorrected(Guid.CreateVersion7(), "Fixed.", Now));

        report.AcceptForCorrection("Verified against source.", Now);
        Assert.Throws<DomainException>(() => report.MarkCorrected(
            Guid.Empty, "Correction saved.", Now));

        var auditId = Guid.CreateVersion7();
        report.MarkCorrected(auditId, "Catalog correction saved.", Now);
        Assert.Equal(CatalogInformationReportStatus.Corrected, report.Status);
        Assert.Equal(auditId, report.CatalogEditAuditEventId);
    }

    [Fact]
    public void Create_EnforcesApprovedTextLimits()
    {
        Assert.Throws<DomainException>(() => CatalogInformationReport.Create(
            Guid.CreateVersion7(), CatalogReportTargetType.Song, Guid.CreateVersion7(),
            CatalogInformationReportReason.Other, null, new string('x', 2001), null, null, Now));
        Assert.Throws<DomainException>(() => CatalogInformationReport.Create(
            Guid.CreateVersion7(), CatalogReportTargetType.Song, Guid.CreateVersion7(),
            CatalogInformationReportReason.Other, null, "Explanation",
            new string('x', 2001), null, Now));
        Assert.Throws<DomainException>(() => CatalogInformationReport.Create(
            Guid.CreateVersion7(), CatalogReportTargetType.Song, Guid.CreateVersion7(),
            CatalogInformationReportReason.Other, null, "Explanation", null,
            new string('x', 1001), Now));
    }

    [Fact]
    public void Reconsideration_IsSingleAndRequiresNewEvidence()
    {
        var report = Create(CatalogReportTargetType.Artist, Guid.CreateVersion7());
        report.Resolve(
            CatalogInformationReportStatus.NotSubstantiated,
            "The existing record is correct.", Now);
        report.RequestReconsideration("New primary source.", Now);

        Assert.Equal("New primary source.", report.ReconsiderationEvidence);
        Assert.Equal(CatalogInformationReportStatus.Submitted, report.Status);
        Assert.Throws<DomainException>(() =>
            report.RequestReconsideration("Another source.", Now.AddHours(1)));
    }

    private static CatalogInformationReport Create(
        CatalogReportTargetType targetType, Guid targetId) =>
        CatalogInformationReport.Create(
            Guid.CreateVersion7(), targetType, targetId,
            CatalogInformationReportReason.IncorrectInformation,
            "biography", "The recorded fact appears inaccurate.",
            "Suggested correction", "Source context", Now);
}
