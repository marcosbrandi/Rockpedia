using System.Net;
using System.Net.ServerSentEvents;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Rockpedia.Api.Data;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Api.Tests;

/// <summary>
/// Live dashboard: the debounced broadcaster coalesces bursts of write
/// notifications, SSE fans invalidations out to bounded subscribers, and
/// the legacy anonymous read-only SignalR hub remains available during
/// the transport comparison.
/// </summary>
public sealed class DashboardLiveTests
{
    [Fact]
    public void BurstOfNotifications_CoalescesIntoOneBroadcast()
    {
        var clock = new ManualTimerProvider();
        var broadcasts = 0;
        using var broadcaster = new DashboardChangeBroadcaster(
            _ => { broadcasts++; return Task.CompletedTask; },
            quietPeriod: TimeSpan.FromMilliseconds(100), timeProvider: clock);

        for (var i = 0; i < 10; i++)
        {
            broadcaster.NotifyDashboardChanged();
            clock.Advance(TimeSpan.FromMilliseconds(20));
        }
        Assert.Equal(0, broadcasts);
        clock.Advance(TimeSpan.FromMilliseconds(80));
        Assert.Equal(1, broadcasts);
        broadcaster.NotifyDashboardChanged();
        clock.Advance(TimeSpan.FromMilliseconds(100));
        Assert.Equal(2, broadcasts);
    }

    private sealed class ManualTimerProvider : TimeProvider
    {
        private ManualTimer? _timer;
        public override ITimer CreateTimer(TimerCallback callback, object? state,
            TimeSpan dueTime, TimeSpan period)
        {
            _timer = new ManualTimer(callback, state);
            _timer.Change(dueTime, period);
            return _timer;
        }
        public void Advance(TimeSpan elapsed) => _timer?.Advance(elapsed);

        private sealed class ManualTimer(TimerCallback callback, object? state) : ITimer
        {
            private TimeSpan _remaining = Timeout.InfiniteTimeSpan;
            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                _remaining = dueTime;
                return true;
            }
            public void Advance(TimeSpan elapsed)
            {
                if (_remaining == Timeout.InfiniteTimeSpan) return;
                _remaining -= elapsed;
                if (_remaining > TimeSpan.Zero) return;
                _remaining = Timeout.InfiniteTimeSpan;
                callback(state);
            }
            public void Dispose() => _remaining = Timeout.InfiniteTimeSpan;
            public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
        }
    }

    [Fact]
    public async Task ThrowingBroadcast_NeverSurfacesToTheNotifier()
    {
        using var broadcaster = new DashboardChangeBroadcaster(
            _ => throw new InvalidOperationException("Hub transport is down."),
            quietPeriod: TimeSpan.FromMilliseconds(50));

        broadcaster.NotifyDashboardChanged();
        await Task.Delay(300);

        // Reaching here without an exception is the assertion; the
        // broadcaster also stays usable for the next change.
        broadcaster.NotifyDashboardChanged();
        await Task.Delay(300);
    }

    [Fact]
    public async Task DashboardHub_NegotiateAnswersAnonymously()
    {
        await using var factory = new DashboardApiFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsync(
            "/hubs/dashboard/negotiate?negotiateVersion=1", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var negotiate = JsonDocument
            .Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.False(string.IsNullOrWhiteSpace(
            negotiate.GetProperty("connectionId").GetString()));
        Assert.True(negotiate.GetProperty("availableTransports").GetArrayLength() > 0);
    }

    [Fact]
    public async Task DashboardEvents_FansOutInvalidationsToAllConnectedClients()
    {
        await using var factory = new DashboardApiFactory();
        using var client = factory.CreateClient();
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        using var response1 = await client.GetAsync(
            "/api/events/dashboard",
            HttpCompletionOption.ResponseHeadersRead,
            cancellation.Token);
        using var response2 = await client.GetAsync(
            "/api/events/dashboard",
            HttpCompletionOption.ResponseHeadersRead,
            cancellation.Token);

        Assert.Equal(HttpStatusCode.OK, response1.StatusCode);
        Assert.Equal(HttpStatusCode.OK, response2.StatusCode);
        Assert.Equal("text/event-stream", response1.Content.Headers.ContentType?.MediaType);
        Assert.True(response1.Headers.CacheControl?.NoCache);
        Assert.Contains("no", response1.Headers.GetValues("X-Accel-Buffering"));

        await using var stream1 = await response1.Content.ReadAsStreamAsync(cancellation.Token);
        await using var stream2 = await response2.Content.ReadAsStreamAsync(cancellation.Token);
        await using var subscriber1 = SseParser.Create(stream1)
            .EnumerateAsync(cancellation.Token)
            .GetAsyncEnumerator(cancellation.Token);
        await using var subscriber2 = SseParser.Create(stream2)
            .EnumerateAsync(cancellation.Token)
            .GetAsyncEnumerator(cancellation.Token);

        Assert.True(await subscriber1.MoveNextAsync());
        Assert.True(await subscriber2.MoveNextAsync());
        Assert.Equal(DashboardEventStream.ConnectedEventName, subscriber1.Current.EventType);
        Assert.Equal(DashboardEventStream.ConnectedEventName, subscriber2.Current.EventType);

        var next1 = subscriber1.MoveNextAsync().AsTask();
        var next2 = subscriber2.MoveNextAsync().AsTask();
        var eventStream = factory.Services.GetRequiredService<DashboardEventStream>();
        await WaitForSubscribersAsync(eventStream, 2, cancellation.Token);

        var timestamp = DateTimeOffset.UtcNow;
        eventStream.Publish(timestamp);

        Assert.True(await next1.WaitAsync(TimeSpan.FromSeconds(3)));
        Assert.True(await next2.WaitAsync(TimeSpan.FromSeconds(3)));
        Assert.Equal(DashboardEventStream.ChangedEventName, subscriber1.Current.EventType);
        Assert.Equal(DashboardEventStream.ChangedEventName, subscriber2.Current.EventType);
        Assert.Equal(timestamp, JsonSerializer.Deserialize<DateTimeOffset>(subscriber1.Current.Data));
        Assert.Equal(timestamp, JsonSerializer.Deserialize<DateTimeOffset>(subscriber2.Current.Data));
    }

    [Fact]
    public async Task DashboardEventStream_CoalescesPendingInvalidationsForSlowSubscribers()
    {
        using var eventStream = new DashboardEventStream();
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using var subscriber = eventStream
            .Subscribe(cancellation.Token)
            .GetAsyncEnumerator(cancellation.Token);

        Assert.True(await subscriber.MoveNextAsync());
        Assert.Equal(DashboardEventStream.ConnectedEventName, subscriber.Current.EventType);
        await WaitForSubscribersAsync(eventStream, 1, cancellation.Token);

        var first = DateTimeOffset.UtcNow;
        var latest = first.AddSeconds(1);
        eventStream.Publish(first);
        eventStream.Publish(latest);

        // The subscriber is deliberately not reading during the burst.
        Assert.True(await subscriber.MoveNextAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(3)));
        Assert.Equal(DashboardEventStream.ChangedEventName, subscriber.Current.EventType);
        Assert.Equal(latest, subscriber.Current.Data);
    }

    private static async Task WaitForSubscribersAsync(
        DashboardEventStream eventStream,
        int expected,
        CancellationToken cancellationToken)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(3);
        while (eventStream.SubscriberCount < expected &&
               DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(10, cancellationToken);
        }

        Assert.Equal(expected, eventStream.SubscriberCount);
    }

    private sealed class DashboardApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _databaseName = Guid.CreateVersion7().ToString();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            Environment.SetEnvironmentVariable(
                "ConnectionStrings__rockpedia",
                "Host=localhost;Database=rockpedia;Username=test;Password=test");
            Environment.SetEnvironmentVariable(
                "Images__StoragePath",
                Path.Combine(Path.GetTempPath(), _databaseName + "-images"));
            Environment.SetEnvironmentVariable(
                "ConnectionStrings__rockpedia-db",
                "Host=localhost;Database=rockpedia-db;Username=test;Password=test");
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["DashboardEvents:PostgresListenerEnabled"] = "false",
                    ["ConnectionStrings:rockpedia"] =
                        "Host=localhost;Database=rockpedia;Username=test;Password=test",
                    ["ConnectionStrings:rockpedia-db"] =
                        "Host=localhost;Database=rockpedia-db;Username=test;Password=test",
                });
            });
            builder.ConfigureServices(services =>
            {
                var contextDescriptors = services
                    .Where(descriptor =>
                        descriptor.ServiceType.FullName is not null &&
                        (descriptor.ServiceType.FullName.Contains(nameof(CatalogDbContext)) ||
                         descriptor.ServiceType.FullName.Contains(nameof(RockpediaDbContext))))
                    .ToList();
                foreach (var descriptor in contextDescriptors)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<CatalogDbContext>(options =>
                    options.UseInMemoryDatabase(_databaseName));
                services.AddDbContext<RockpediaDbContext>(options =>
                    options.UseInMemoryDatabase(_databaseName + "-legacy"));
            });
        }
    }
}
