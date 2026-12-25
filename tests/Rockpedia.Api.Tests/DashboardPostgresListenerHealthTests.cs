namespace Rockpedia.Api.Tests;

public sealed class DashboardPostgresListenerHealthTests
{
    [Fact]
    public void HealthTracksConnectionNotificationsAndFailuresWithoutExposingExceptionMessages()
    {
        var health = new DashboardPostgresListenerHealth(enabled: true);

        Assert.False(health.Snapshot().Connected);
        health.MarkConnected(DateTimeOffset.Parse("2026-12-25T12:00:00Z"));
        health.MarkNotificationReceived(DateTimeOffset.Parse("2026-12-25T12:01:00Z"));

        var connected = health.Snapshot();
        Assert.True(connected.Connected);
        Assert.Equal(0, connected.ConsecutiveFailures);
        Assert.Equal(DateTimeOffset.Parse("2026-12-25T12:01:00Z"), connected.LastNotificationAtUtc);

        health.MarkDisconnected(
            DateTimeOffset.Parse("2026-12-25T12:02:00Z"),
            new InvalidOperationException("sensitive connection details"));

        var disconnected = health.Snapshot();
        Assert.False(disconnected.Connected);
        Assert.Equal(1, disconnected.ConsecutiveFailures);
        Assert.Equal(nameof(InvalidOperationException), disconnected.LastFailureType);
        Assert.DoesNotContain("sensitive", disconnected.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DisabledListenerIsReportedAsDisabled()
    {
        var health = new DashboardPostgresListenerHealth(enabled: false);

        Assert.False(health.Snapshot().Enabled);
        Assert.False(health.Snapshot().Connected);
    }
}
