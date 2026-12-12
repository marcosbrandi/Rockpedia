using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Tests.Auditing;

public sealed class AuditEventTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

    private static AuditEvent CreateEvent(long sequence, string previousHash, string operation = "publish") =>
        AuditEvent.Create(
            sequence,
            Now,
            AuditActorType.Admin,
            "admin-1",
            Guid.CreateVersion7(),
            "Artist",
            Guid.CreateVersion7(),
            operation,
            beforeJson: """{"status":"draft"}""",
            afterJson: """{"status":"published"}""",
            AuditOutcome.Succeeded,
            failureReason: null,
            previousHash);

    [Fact]
    public void Row_hash_chains_from_previous_hash_and_verifies()
    {
        var first = CreateEvent(1, AuditEvent.GenesisHash);
        var second = CreateEvent(2, first.RowHash);

        Assert.Equal(64, first.RowHash.Length);
        Assert.True(first.HasValidRowHash());
        Assert.True(second.HasValidRowHash());
        Assert.NotEqual(first.RowHash, second.RowHash);
    }

    [Fact]
    public void Different_payload_produces_different_hash()
    {
        var publish = CreateEvent(1, AuditEvent.GenesisHash, "publish");
        var archive = CreateEvent(1, AuditEvent.GenesisHash, "archive");

        Assert.NotEqual(publish.RowHash, archive.RowHash);
    }

    [Fact]
    public void Failed_event_requires_failure_reason()
    {
        Assert.Throws<DomainException>(() => AuditEvent.Create(
            1,
            Now,
            AuditActorType.Agent,
            "agent-1",
            Guid.CreateVersion7(),
            "Title",
            Guid.CreateVersion7(),
            "create",
            beforeJson: null,
            afterJson: null,
            AuditOutcome.Failed,
            failureReason: null,
            AuditEvent.GenesisHash));
    }

    [Fact]
    public void Sequence_must_be_positive()
    {
        Assert.Throws<DomainException>(() => CreateEvent(0, AuditEvent.GenesisHash));
    }
}
