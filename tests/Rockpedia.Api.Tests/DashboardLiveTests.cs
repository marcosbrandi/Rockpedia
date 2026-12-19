using System.Net;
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
/// notifications into one broadcast after a quiet period, and the
/// anonymous read-only hub answers negotiate at /hubs/dashboard.
/// </summary>
public sealed class DashboardLiveTests
{
    [Fact]
    public async Task BurstOfNotifications_CoalescesIntoOneBroadcast()
    {
        var broadcasts = 0;
        using var broadcaster = new DashboardChangeBroadcaster(
            _ =>
            {
                Interlocked.Increment(ref broadcasts);
                return Task.CompletedTask;
            },
            quietPeriod: TimeSpan.FromMilliseconds(100));

        for (var i = 0; i < 10; i++)
        {
            broadcaster.NotifyDashboardChanged();
            await Task.Delay(20);
        }

        // The runner may pause the test thread long enough for the timer
        // to elapse; assert the coalesced result after the quiet period
        // instead of assuming wall-clock scheduling precision.
        await Task.Delay(400);
        Assert.Equal(1, Volatile.Read(ref broadcasts));

        // A later, separate change broadcasts again.
        broadcaster.NotifyDashboardChanged();
        await Task.Delay(400);
        Assert.Equal(2, Volatile.Read(ref broadcasts));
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
