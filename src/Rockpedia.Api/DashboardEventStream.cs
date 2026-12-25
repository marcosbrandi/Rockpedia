using System.Collections.Concurrent;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace Rockpedia.Api;

/// <summary>
/// Fans dashboard invalidations out to connected SSE clients. Each client
/// receives a bounded, single-item queue: dashboard events are hints to
/// refetch current aggregates, so coalescing a burst is safer than allowing
/// a slow client to accumulate an unbounded backlog.
/// </summary>
public sealed class DashboardEventStream : IDisposable
{
    public const string ChangedEventName = "DashboardChanged";
    public const string ConnectedEventName = "connected";
    public const string HeartbeatEventName = "heartbeat";

    private static readonly TimeSpan DefaultHeartbeatInterval = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan DefaultReconnectInterval = TimeSpan.FromSeconds(3);

    private readonly ConcurrentDictionary<Guid, Channel<DateTimeOffset>> _subscribers = new();
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _heartbeatInterval;
    private bool _disposed;

    public DashboardEventStream(
        TimeProvider? timeProvider = null,
        TimeSpan? heartbeatInterval = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
        _heartbeatInterval = heartbeatInterval ?? DefaultHeartbeatInterval;
        if (_heartbeatInterval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(heartbeatInterval), "The heartbeat interval must be positive.");
        }
    }

    public int SubscriberCount => _subscribers.Count;

    public void Publish(DateTimeOffset? occurredAt = null)
    {
        if (_disposed)
        {
            return;
        }

        var timestamp = occurredAt ?? _timeProvider.GetUtcNow();
        foreach (var subscriber in _subscribers.Values)
        {
            subscriber.Writer.TryWrite(timestamp);
        }
    }

    public async IAsyncEnumerable<SseItem<DateTimeOffset>> Subscribe(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var channel = Channel.CreateBounded<DateTimeOffset>(
            new BoundedChannelOptions(1)
            {
                AllowSynchronousContinuations = false,
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = false
            });

        var subscriptionId = Guid.NewGuid();
        if (_disposed || !_subscribers.TryAdd(subscriptionId, channel))
        {
            channel.Writer.TryComplete();
            yield break;
        }

        try
        {
            // Flush the HTTP response immediately so clients can establish the
            // stream without waiting for the first domain change or heartbeat.
            yield return new SseItem<DateTimeOffset>(
                _timeProvider.GetUtcNow(),
                ConnectedEventName)
            {
                ReconnectionInterval = DefaultReconnectInterval
            };

            var waitForData = channel.Reader.WaitToReadAsync(cancellationToken).AsTask();

            while (!cancellationToken.IsCancellationRequested)
            {
                using var heartbeatCancellation =
                    CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                var heartbeat = Task.Delay(_heartbeatInterval, heartbeatCancellation.Token);
                var completed = await Task.WhenAny(waitForData, heartbeat);

                if (completed == heartbeat)
                {
                    await heartbeat;
                    yield return new SseItem<DateTimeOffset>(
                        _timeProvider.GetUtcNow(),
                        HeartbeatEventName);
                    continue;
                }

                heartbeatCancellation.Cancel();
                if (!await waitForData)
                {
                    yield break;
                }

                while (channel.Reader.TryRead(out var occurredAt))
                {
                    yield return new SseItem<DateTimeOffset>(
                        occurredAt,
                        ChangedEventName)
                    {
                        ReconnectionInterval = DefaultReconnectInterval
                    };
                }

                waitForData = channel.Reader.WaitToReadAsync(cancellationToken).AsTask();
            }
        }
        finally
        {
            _subscribers.TryRemove(subscriptionId, out _);
            channel.Writer.TryComplete();
        }
    }

    public void Dispose()
    {
        _disposed = true;
        foreach (var subscriber in _subscribers.Values)
        {
            subscriber.Writer.TryComplete();
        }

        _subscribers.Clear();
    }
}
