using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Tests.Catalog;

public sealed class SourceEvidenceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 1, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Source_Create_TrimsAndDefaultsActive()
    {
        var source = Source.Create(
            "  Sabbath Bloody Sabbath liner notes  ", SourceType.LinerNotes,
            "  Warner Bros. ", 1973, null, Now);
        Assert.Equal("Sabbath Bloody Sabbath liner notes", source.Title);
        Assert.Equal("Warner Bros.", source.AuthorOrPublisher);
        Assert.Equal(1973, source.Year);
        Assert.True(source.IsActive);
        Assert.False(source.IsDeleted);
    }

    [Theory]
    [InlineData("book", SourceType.Book)]
    [InlineData("website", SourceType.Website)]
    [InlineData("liner_notes", SourceType.LinerNotes)]
    [InlineData("interview", SourceType.Interview)]
    [InlineData("other", SourceType.Other)]
    public void SourceType_ParsesStorageValues(string value, SourceType expected)
    {
        Assert.Equal(expected, SourceTypeExtensions.ParseSourceType(value));
        Assert.Equal(value, expected.ToStorageValue());
    }

    [Fact]
    public void Source_RejectsUnknownTypeBadYearAndBadUrl()
    {
        Assert.Throws<DomainException>(() =>
            SourceTypeExtensions.ParseSourceType("podcast"));
        Assert.Throws<DomainException>(() =>
            Source.Create("Title", SourceType.Book, null, 999, null, Now));
        Assert.Throws<DomainException>(() =>
            Source.Create("Title", SourceType.Website, null, null,
                "not-a-url", Now));
        Assert.Throws<DomainException>(() =>
            Source.Create("Title", SourceType.Website, null, null,
                "ftp://example.org/page", Now));
        var ok = Source.Create("Title", SourceType.Website, null, null,
            "https://example.org/page", Now);
        Assert.Equal("https://example.org/page", ok.Url);
    }

    [Fact]
    public void Source_DeactivateDeleteRestore()
    {
        var source = Source.Create("Title", SourceType.Book, null, null, null, Now);
        source.Deactivate(Now);
        Assert.False(source.IsActive);
        source.Activate(Now);
        Assert.True(source.IsActive);
        source.SoftDelete(Now);
        Assert.Throws<DomainException>(() => source.SoftDelete(Now));
        source.Restore(Now);
        Assert.False(source.IsDeleted);
    }

    [Theory]
    [InlineData(EvidenceTargetType.LineUpMember)]
    [InlineData(EvidenceTargetType.TitleCredit)]
    [InlineData(EvidenceTargetType.SongCredit)]
    [InlineData(EvidenceTargetType.RecordingCredit)]
    [InlineData(EvidenceTargetType.PersonActivityPeriod)]
    public void Evidence_HasExactlyOneTarget(EvidenceTargetType targetType)
    {
        var targetId = Guid.CreateVersion7();
        var evidence = Evidence.Create(
            Guid.CreateVersion7(), targetType, targetId,
            "  supports the credit  ", " p. 12 ", Now);
        Assert.Equal(targetType, evidence.TargetType);
        Assert.Equal(targetId, evidence.TargetId);
        Assert.Equal("supports the credit", evidence.Note);
        Assert.Equal("p. 12", evidence.Locator);
        var set = new[]
        {
            evidence.LineUpMemberId, evidence.TitleCreditId, evidence.SongCreditId,
            evidence.RecordingCreditId, evidence.PersonActivityPeriodId,
        }.Count(id => id is not null);
        Assert.Equal(1, set);
    }

    [Fact]
    public void Evidence_ParsesTargetTypeAndRejectsUnknown()
    {
        Assert.Equal(
            EvidenceTargetType.PersonActivityPeriod,
            EvidenceTargetTypeExtensions.ParseEvidenceTargetType(
                "person_activity_period"));
        Assert.Throws<DomainException>(() =>
            EvidenceTargetTypeExtensions.ParseEvidenceTargetType("artist"));
    }

    [Fact]
    public void Evidence_UpdateDeleteRestore()
    {
        var evidence = Evidence.Create(
            Guid.CreateVersion7(), EvidenceTargetType.TitleCredit,
            Guid.CreateVersion7(), null, null, Now);
        evidence.Update("note", "track 3", Now);
        Assert.Equal("note", evidence.Note);
        Assert.Equal("track 3", evidence.Locator);
        evidence.SoftDelete(Now);
        Assert.Throws<DomainException>(() => evidence.Update("x", null, Now));
        evidence.Restore(Now);
        Assert.False(evidence.IsDeleted);
    }
}
