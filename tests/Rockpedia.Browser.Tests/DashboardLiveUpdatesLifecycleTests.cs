using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Rockpedia.Web;

namespace Rockpedia.Browser.Tests;

public sealed class DashboardLiveUpdatesLifecycleTests
{
    [Fact]
    public async Task StartDuringStop_WaitsForShutdown_AndStartsANewStream()
    {
        var streams = new ConcurrentQueue<ControlledSseStream>();
        var handler = new StreamingHandler(streams);
        var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://rockpedia.test/")
        };
        var liveUpdates = new DashboardLiveUpdates(client);

        await liveUpdates.StartAsync();

        var firstStream = await WaitForStreamAsync(streams, 1);
        await firstStream.BlockedRead.WaitAsync(TimeSpan.FromSeconds(5));

        // StopAsync has entered its shutdown path and is waiting for the
        // in-flight stream read to finish. A concurrent page initialization
        // must wait, rather than silently treating the stopping task as active.
        var stop = liveUpdates.StopAsync();
        var restart = liveUpdates.StartAsync();

        firstStream.ReleaseBlockedRead();
        await stop.WaitAsync(TimeSpan.FromSeconds(5));
        await restart.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(2, handler.RequestCount);

        await liveUpdates.StopAsync();
        await liveUpdates.DisposeAsync();
    }

    [Fact]
    public async Task DisposeDuringPendingRead_WaitsForShutdown_AndRejectsRestart()
    {
        var streams = new ConcurrentQueue<ControlledSseStream>();
        var handler = new StreamingHandler(streams);
        var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://rockpedia.test/")
        };
        var liveUpdates = new DashboardLiveUpdates(client);
        await liveUpdates.StartAsync();
        var stream = await WaitForStreamAsync(streams, 1);
        await stream.BlockedRead.WaitAsync(TimeSpan.FromSeconds(5));

        var dispose = liveUpdates.DisposeAsync().AsTask();
        var restart = liveUpdates.StartAsync();
        stream.ReleaseBlockedRead();

        await dispose.WaitAsync(TimeSpan.FromSeconds(5));
        await Assert.ThrowsAsync<ObjectDisposedException>(
            () => restart.WaitAsync(TimeSpan.FromSeconds(5)));
        await liveUpdates.DisposeAsync();
        await liveUpdates.StopAsync();
        Assert.Equal(1, handler.RequestCount);
    }

    [Fact]
    public async Task StopDuringDispose_DoesNotOpenAnotherStream()
    {
        var streams = new ConcurrentQueue<ControlledSseStream>();
        var handler = new StreamingHandler(streams);
        var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://rockpedia.test/")
        };
        var liveUpdates = new DashboardLiveUpdates(client);
        await liveUpdates.StartAsync();
        var stream = await WaitForStreamAsync(streams, 1);
        await stream.BlockedRead.WaitAsync(TimeSpan.FromSeconds(5));

        var dispose = liveUpdates.DisposeAsync().AsTask();
        var stop = liveUpdates.StopAsync();
        stream.ReleaseBlockedRead();

        await Task.WhenAll(dispose, stop).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(1, handler.RequestCount);
    }

    private static async Task<ControlledSseStream> WaitForStreamAsync(
        ConcurrentQueue<ControlledSseStream> streams,
        int expectedCount)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(5);
        while (DateTimeOffset.UtcNow < deadline)
        {
            if (streams.Count >= expectedCount && streams.TryPeek(out var stream))
            {
                if (expectedCount == 1)
                {
                    return stream;
                }

                return streams.ToArray()[expectedCount - 1];
            }

            await Task.Delay(10);
        }

        throw new TimeoutException($"Expected {expectedCount} SSE stream(s).");
    }

    private sealed class StreamingHandler(
        ConcurrentQueue<ControlledSseStream> streams) : HttpMessageHandler
    {
        private int _requestCount;

        public int RequestCount => Volatile.Read(ref _requestCount);

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var requestNumber = Interlocked.Increment(ref _requestCount);
            var stream = new ControlledSseStream(holdSecondRead: requestNumber == 1);
            streams.Enqueue(stream);

            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StreamContent(stream)
            };
            response.Content.Headers.ContentType =
                new MediaTypeHeaderValue("text/event-stream");

            return Task.FromResult(response);
        }
    }

    private sealed class ControlledSseStream(bool holdSecondRead) : Stream
    {
        private static readonly byte[] ConnectedEvent =
            Encoding.UTF8.GetBytes("event: connected\ndata: 2026-12-25T00:00:00Z\n\n");

        private readonly TaskCompletionSource _blockedRead =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _releaseRead =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _readCount;

        public Task BlockedRead => _blockedRead.Task;

        public void ReleaseBlockedRead() => _releaseRead.TrySetResult();

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override async ValueTask<int> ReadAsync(
            Memory<byte> buffer,
            CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref _readCount) == 1)
            {
                ConnectedEvent.AsSpan().CopyTo(buffer.Span);
                return ConnectedEvent.Length;
            }

            if (holdSecondRead)
            {
                _blockedRead.TrySetResult();
                // Deliberately ignore cancellation to model a transport read
                // that has not completed when a page is stopped.
                await _releaseRead.Task;
                return 0;
            }

            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return 0;
        }

        public override Task<int> ReadAsync(
            byte[] buffer,
            int offset,
            int count,
            CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override int Read(byte[] buffer, int offset, int count) =>
            ReadAsync(buffer, offset, count, CancellationToken.None)
                .GetAwaiter().GetResult();

        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) =>
            throw new NotSupportedException();
        public override void SetLength(long value) =>
            throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) =>
            throw new NotSupportedException();
    }
}
