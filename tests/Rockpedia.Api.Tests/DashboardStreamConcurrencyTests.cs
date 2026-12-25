namespace Rockpedia.Api.Tests;

/// <summary>
/// In-process concurrency and cleanup regression checks, not a network load benchmark.
/// </summary>
public sealed class DashboardStreamConcurrencyTests
{
    [Fact]
    public async Task ManySubscribers_ReceiveInvalidations_AndReleaseSubscriptions()
    {
        const int count = 128;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var stream = new DashboardEventStream(heartbeatInterval: TimeSpan.FromMinutes(1));
        var subscribers = Enumerable.Range(0, count)
            .Select(_ => stream.Subscribe(timeout.Token).GetAsyncEnumerator(timeout.Token))
            .ToArray();
        try
        {
            foreach (var subscriber in subscribers)
            {
                Assert.True(await subscriber.MoveNextAsync());
                Assert.Equal(DashboardEventStream.ConnectedEventName, subscriber.Current.EventType);
            }
            Assert.Equal(count, stream.SubscriberCount);
            var pending = subscribers.Select(s => s.MoveNextAsync().AsTask()).ToArray();
            var timestamp = DateTimeOffset.UtcNow;
            stream.Publish(timestamp);
            var received = await Task.WhenAll(pending).WaitAsync(timeout.Token);
            Assert.All(received, value => Assert.True(value));
            Assert.All(subscribers, s =>
            {
                Assert.Equal(DashboardEventStream.ChangedEventName, s.Current.EventType);
                Assert.Equal(timestamp, s.Current.Data);
            });
        }
        finally
        {
            foreach (var subscriber in subscribers)
                await subscriber.DisposeAsync();
        }
        Assert.Equal(0, stream.SubscriberCount);
    }

    [Fact]
    public async Task SlowSubscriber_ReceivesLatestInvalidationAfterBurst()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var stream = new DashboardEventStream(heartbeatInterval: TimeSpan.FromMinutes(1));
        await using var subscriber = stream.Subscribe(timeout.Token).GetAsyncEnumerator(timeout.Token);
        Assert.True(await subscriber.MoveNextAsync());
        var start = DateTimeOffset.UtcNow;
        for (var i = 0; i < 1000; i++)
            stream.Publish(start.AddMilliseconds(i));
        Assert.True(await subscriber.MoveNextAsync());
        Assert.Equal(DashboardEventStream.ChangedEventName, subscriber.Current.EventType);
        Assert.Equal(start.AddMilliseconds(999), subscriber.Current.Data);
    }
}
