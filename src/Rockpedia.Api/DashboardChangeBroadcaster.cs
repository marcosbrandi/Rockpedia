using Rockpedia.Application.Dashboard;

namespace Rockpedia.Api;

/// <summary>
/// Debounced bridge from <see cref="IDashboardChangeNotifier"/> (called
/// by the catalog unit of work after every successful commit) to the
/// live dashboard transports. Bursts of writes coalesce into a single
/// invalidation once notifications have been quiet for the quiet period
/// (2 seconds by default), so bulk edits and ingestion promotion do not
/// stampede connected dashboards into refetching per record. The
/// broadcast delegate is injected so the debounce logic is testable
/// without a transport; the host currently publishes to SSE and the
/// existing SignalR hub during the migration prototype. Notification
/// and broadcast failures are swallowed: live updates are best-effort
/// and must never fail or block a catalog write.
/// </summary>
public sealed class DashboardChangeBroadcaster : IDashboardChangeNotifier, IDisposable
{
    /// <summary>Client event name broadcast to dashboard subscribers.</summary>
    public const string ChangedEventName = "DashboardChanged";

    public static readonly TimeSpan DefaultQuietPeriod = TimeSpan.FromSeconds(2);

    private readonly Func<CancellationToken, Task> _broadcast;
    private readonly TimeSpan _quietPeriod;
    private readonly TimeProvider _timeProvider;
    private readonly object _gate = new();
    private ITimer? _timer;
    private bool _disposed;

    public DashboardChangeBroadcaster(
        Func<CancellationToken, Task> broadcast,
        TimeSpan? quietPeriod = null,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(broadcast);
        _broadcast = broadcast;
        _quietPeriod = quietPeriod ?? DefaultQuietPeriod;
        if (_quietPeriod < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quietPeriod), "The quiet period cannot be negative.");
        }

        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public void NotifyDashboardChanged()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            // (Re)arm the one-shot timer: every notification pushes the
            // broadcast out by a full quiet period, so only a burst that
            // has actually settled produces one broadcast.
            _timer ??= _timeProvider.CreateTimer(
                static state => ((DashboardChangeBroadcaster)state!).OnQuietPeriodElapsed(),
                this,
                Timeout.InfiniteTimeSpan,
                Timeout.InfiniteTimeSpan);
            _timer.Change(_quietPeriod, Timeout.InfiniteTimeSpan);
        }
    }

    private void OnQuietPeriodElapsed()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }
        }

        _ = BroadcastSafelyAsync();
    }

    private async Task BroadcastSafelyAsync()
    {
        try
        {
            await _broadcast(CancellationToken.None);
        }
        catch (Exception)
        {
            // Best-effort: a failed broadcast only means dashboards keep
            // showing the previous aggregation until the next change.
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _timer?.Dispose();
            _timer = null;
        }
    }
}
