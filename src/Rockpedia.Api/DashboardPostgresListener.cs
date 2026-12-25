using Npgsql;
using Rockpedia.Application.Dashboard;

namespace Rockpedia.Api;

/// <summary>
/// One dedicated PostgreSQL listener per API replica. Notifications are hints;
/// reconnecting always invalidates local snapshots to cover missed commits.
/// </summary>
public sealed class DashboardPostgresListener(
    string connectionString,
    IDashboardChangeNotifier notifier,
    ILogger<DashboardPostgresListener> logger,
    DashboardPostgresListenerHealth? health = null,
    TimeProvider? timeProvider = null) : BackgroundService
{
    public const string Channel = "rockpedia_dashboard_changes";
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var delay = TimeSpan.FromSeconds(1);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = new NpgsqlConnection(connectionString);
                await connection.OpenAsync(stoppingToken);
                connection.Notification += (_, args) =>
                {
                    if (args.Channel != Channel)
                        return;

                    health?.MarkNotificationReceived(_timeProvider.GetUtcNow());
                    notifier.NotifyDashboardChanged();
                };
                await using (var command = new NpgsqlCommand("LISTEN " + Channel, connection))
                    await command.ExecuteNonQueryAsync(stoppingToken);

                // LISTEN is active before the refresh, closing the startup and
                // reconnect gap without relying on sequence allocation order.
                health?.MarkConnected(_timeProvider.GetUtcNow());
                notifier.NotifyDashboardChanged();
                logger.LogInformation("Dashboard PostgreSQL listener connected.");
                delay = TimeSpan.FromSeconds(1);
                while (!stoppingToken.IsCancellationRequested)
                    await connection.WaitAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                health?.MarkDisconnected(_timeProvider.GetUtcNow(), ex);
                logger.LogWarning(ex, "Dashboard PostgreSQL listener disconnected; retrying in {Delay}.", delay);
                try { await Task.Delay(delay, _timeProvider, stoppingToken); }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                delay = TimeSpan.FromSeconds(Math.Min(delay.TotalSeconds * 2, 30));
            }
        }

        health?.MarkDisconnected(_timeProvider.GetUtcNow());
    }
}
