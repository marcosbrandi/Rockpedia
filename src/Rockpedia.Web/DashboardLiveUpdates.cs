using System.Net.Http.Headers;
using System.Net.ServerSentEvents;

namespace Rockpedia.Web;

/// <summary>
/// Owns one same-origin SSE connection while the dashboard is active.
/// Reconnection always requests a fresh snapshot because events are
/// invalidation hints, not a durable client-side event log.
/// </summary>
public sealed class DashboardLiveUpdates(HttpClient httpClient) : IAsyncDisposable
{
    private static readonly TimeSpan StreamInactivityTimeout = TimeSpan.FromSeconds(45);

    private readonly HttpClient _httpClient =
        httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    private readonly SemaphoreSlim _lifecycle = new(1, 1);
    private CancellationTokenSource? _cancellation;
    private Task? _runTask;
    private bool _disposed;

    public event Action? Changed;
    public event Action<bool>? ConnectionChanged;

    public async Task StartAsync()
    {
        await _lifecycle.WaitAsync();
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_runTask is { IsCompleted: false })
            {
                return;
            }

            _cancellation?.Dispose();
            _cancellation = new CancellationTokenSource();
            _runTask = RunAsync(_cancellation.Token);
        }
        finally
        {
            _lifecycle.Release();
        }
    }

    public async Task StopAsync()
    {
        Task? runTask;
        await _lifecycle.WaitAsync();
        try
        {
            _cancellation?.Cancel();
            runTask = _runTask;
        }
        finally
        {
            _lifecycle.Release();
        }

        if (runTask is not null)
        {
            try
            {
                await runTask;
            }
            catch (OperationCanceledException)
            {
                // Expected when the dashboard leaves the page.
            }
        }

        await _lifecycle.WaitAsync();
        try
        {
            _cancellation?.Dispose();
            _cancellation = null;
            _runTask = null;
        }
        finally
        {
            _lifecycle.Release();
        }
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        var retryDelay = TimeSpan.FromSeconds(1);

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    new Uri(_httpClient.BaseAddress!, "api/events/dashboard"));
                request.Headers.Accept.Add(
                    new MediaTypeWithQualityHeaderValue("text/event-stream"));

                using var response = await _httpClient.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);
                response.EnsureSuccessStatusCode();

                if (!string.Equals(
                    response.Content.Headers.ContentType?.MediaType,
                    "text/event-stream",
                    StringComparison.OrdinalIgnoreCase))
                {
                    throw new HttpRequestException(
                        "The dashboard live-update endpoint did not return an SSE response.");
                }

                await using var stream =
                    await response.Content.ReadAsStreamAsync(cancellationToken);
                await using var events = SseParser.Create(stream)
                    .EnumerateAsync(cancellationToken)
                    .GetAsyncEnumerator(cancellationToken);

                retryDelay = TimeSpan.FromSeconds(1);
                NotifyChanged();

                while (true)
                {
                    bool hasEvent;
                    try
                    {
                        // Heartbeats are part of the connection contract. If no
                        // event arrives for longer than two heartbeat intervals,
                        // treat the stream as stale and enter normal reconnect.
                        hasEvent = await events.MoveNextAsync().AsTask().WaitAsync(
                            StreamInactivityTimeout,
                            cancellationToken);
                    }
                    catch (TimeoutException)
                    {
                        throw new IOException(
                            "The dashboard live-update stream became inactive.");
                    }

                    if (!hasEvent)
                    {
                        throw new IOException("The dashboard live-update stream ended.");
                    }

                    var item = events.Current;
                    if (string.Equals(
                        item.EventType,
                        DashboardEventStream.ConnectedEventName,
                        StringComparison.Ordinal) ||
                        string.Equals(
                            item.EventType,
                            DashboardEventStream.HeartbeatEventName,
                            StringComparison.Ordinal))
                    {
                        SetConnectionState(true);
                    }
                    else if (string.Equals(
                        item.EventType,
                        DashboardEventStream.ChangedEventName,
                        StringComparison.Ordinal))
                    {
                        SetConnectionState(true);
                        NotifyChanged();
                    }
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception)
            {
                SetConnectionState(false);
                try
                {
                    await Task.Delay(retryDelay, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                retryDelay = TimeSpan.FromSeconds(
                    Math.Min(retryDelay.TotalSeconds * 2, 30));
            }
        }

        SetConnectionState(false);
    }

    private void NotifyChanged() => Changed?.Invoke();

    private void SetConnectionState(bool connected) =>
        ConnectionChanged?.Invoke(connected);

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        await StopAsync();
        _disposed = true;
        _httpClient.Dispose();
        _lifecycle.Dispose();
    }
}
