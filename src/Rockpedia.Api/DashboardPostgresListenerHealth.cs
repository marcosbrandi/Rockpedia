namespace Rockpedia.Api;

public sealed record DashboardPostgresListenerHealthSnapshot(
    bool Enabled,
    bool Connected,
    DateTimeOffset? LastConnectedAtUtc,
    DateTimeOffset? LastNotificationAtUtc,
    DateTimeOffset? LastFailureAtUtc,
    int ConsecutiveFailures,
    string? LastFailureType);

/// <summary>
/// Process-local operational state for this API replica's PostgreSQL LISTEN connection.
/// It deliberately exposes timestamps and exception type only, never connection details.
/// </summary>
public sealed class DashboardPostgresListenerHealth(bool enabled)
{
    private readonly object _gate = new();
    private bool _connected;
    private DateTimeOffset? _lastConnectedAtUtc;
    private DateTimeOffset? _lastNotificationAtUtc;
    private DateTimeOffset? _lastFailureAtUtc;
    private int _consecutiveFailures;
    private string? _lastFailureType;

    public DashboardPostgresListenerHealthSnapshot Snapshot()
    {
        lock (_gate)
        {
            return new DashboardPostgresListenerHealthSnapshot(
                enabled,
                _connected,
                _lastConnectedAtUtc,
                _lastNotificationAtUtc,
                _lastFailureAtUtc,
                _consecutiveFailures,
                _lastFailureType);
        }
    }

    public void MarkConnected(DateTimeOffset now)
    {
        lock (_gate)
        {
            _connected = true;
            _lastConnectedAtUtc = now;
            _consecutiveFailures = 0;
            _lastFailureType = null;
        }
    }

    public void MarkNotificationReceived(DateTimeOffset now)
    {
        lock (_gate)
        {
            if (_connected)
                _lastNotificationAtUtc = now;
        }
    }

    public void MarkDisconnected(DateTimeOffset now, Exception? exception = null)
    {
        lock (_gate)
        {
            _connected = false;
            if (exception is null)
                return;

            _lastFailureAtUtc = now;
            _consecutiveFailures++;
            _lastFailureType = exception.GetType().Name;
        }
    }
}
