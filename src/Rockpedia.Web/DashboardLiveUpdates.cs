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
        await _lifecycle.WaitAsync();
        try
        {
            if (_disposed)
            {
                return;
            }

            _cancellation?.Cancel();
            try
            {
                if (_runTask is not null)
                {
                    await _runTask;
                }
            }
            catch (OperationCanceledException)
            {
                // Expected when the dashboard leaves the page.
            }
            finally
            {
                _cancellation?.Dispose();
                _cancellation = null;
                _runTask = null;
            }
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
                // A connection-specific token lets an inactivity timeout cancel
                // the pending SSE read and dispose the old response before retry.
                using var connectionCancellation =
                    CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                using var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    new Uri(_httpClient.BaseAddress!, "api/events/dashboard"));
                request.Headers.Accept.Add(
                    new MediaTypeWithQualityHeaderValue("text/event-stream"));

                using var response = await _httpClient.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    connectionCancellation.Token);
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
                    await response.Content.ReadAsStreamAsync(connectionCancellation.Token);
                await using var events = SseParser.Create(stream)
                    .EnumerateAsync(connectionCancellation.Token)
                    .GetAsyncEnumerator(connectionCancellation.Token);

                retryDelay = TimeSpan.FromSeconds(1);
                NotifyChanged();

                while (true)
                {
                    // Reset the inactivity deadline for every event. Canceling
                    // this token interrupts MoveNextAsync itself; WaitAsync alone
                    // would only stop awaiting it and leave the read pending.
                    connectionCancellation.CancelAfter(StreamInactivityTimeout);

                    bool hasEvent;
                    try
                    {
                        hasEvent = await events.MoveNextAsync();
                    }
                    catch (OperationCanceledException)
                        when (!cancellationToken.IsCancellationRequested)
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
                        "connected",
                        StringComparison.Ordinal) ||
                        string.Equals(
                            item.EventType,
                            "heartbeat",
                            StringComparison.Ordinal))
                    {
                        SetConnectionState(true);
                    }
                    else if (string.Equals(
                        item.EventType,
                        "DashboardChanged",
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
        await _lifecycle.WaitAsync();
        try
        {
            if (_disposed)
            {
                return;
            }

            // Mark disposed before releasing the lifecycle gate so a concurrent
            // StartAsync cannot create a new stream while resources are closing.
            _disposed = true;
            _cancellation?.Cancel();
            try
            {
                if (_runTask is not null)
                {
                    await _runTask;
                }
            }
            catch (OperationCanceledException)
            {
                // Expected during disposal.
            }
            finally
            {
                _cancellation?.Dispose();
                _cancellation = null;
                _runTask = null;
                _httpClient.Dispose();
            }
        }
        finally
        {
            _lifecycle.Release();
        }
    }
}
