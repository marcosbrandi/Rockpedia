using Npgsql;

namespace Rockpedia.Api;

public sealed record DashboardOutboxMaintenanceOptions(
    int RetentionDays = 30,
    int IntervalMinutes = 360,
    int BatchSize = 1000,
    int MaxBatchesPerRun = 10);

/// <summary>
/// Bounds outbox growth without long-running deletes. Notifications are hints;
/// the outbox is retained for a configurable diagnostic window.
/// </summary>
public sealed class DashboardOutboxMaintenanceService(
    string connectionString,
    DashboardOutboxMaintenanceOptions options,
    ILogger<DashboardOutboxMaintenanceService> logger,
    TimeProvider? timeProvider = null) : BackgroundService
{
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public async Task<int> CleanupOnceAsync(CancellationToken cancellationToken)
    {
        var cutoff = _timeProvider.GetUtcNow().AddDays(-options.RetentionDays);
        var deletedTotal = 0;

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        for (var batch = 0; batch < options.MaxBatchesPerRun; batch++)
        {
            await using var command = new NpgsqlCommand("""
                WITH expired AS (
                    SELECT id
                    FROM dashboard_change_outbox
                    WHERE occurred_at_utc < @cutoff
                    ORDER BY occurred_at_utc
                    LIMIT @batchSize
                    FOR UPDATE SKIP LOCKED
                )
                DELETE FROM dashboard_change_outbox AS outbox
                USING expired
                WHERE outbox.id = expired.id;
                """, connection);
            command.Parameters.AddWithValue("cutoff", cutoff);
            command.Parameters.AddWithValue("batchSize", options.BatchSize);
            var deleted = await command.ExecuteNonQueryAsync(cancellationToken);
            deletedTotal += deleted;

            if (deleted < options.BatchSize)
                break;
        }

        return deletedTotal;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromMinutes(options.IntervalMinutes);
        while (!stoppingToken.IsCancellationRequested)
        {
            var nextDelay = interval;
            try
            {
                var deleted = await CleanupOnceAsync(stoppingToken);
                if (deleted > 0)
                    logger.LogInformation(
                        "Removed {DeletedRows} expired dashboard outbox rows older than {RetentionDays} days.",
                        deleted, options.RetentionDays);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                // A database may still be starting when the API host starts.
                // Retry transient failures quickly rather than waiting a full cleanup interval.
                nextDelay = TimeSpan.FromMinutes(1);
                logger.LogError(exception, "Dashboard outbox cleanup failed; it will retry after {RetryMinutes} minute.",
                    nextDelay.TotalMinutes);
            }

            try
            {
                await Task.Delay(nextDelay, _timeProvider, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
