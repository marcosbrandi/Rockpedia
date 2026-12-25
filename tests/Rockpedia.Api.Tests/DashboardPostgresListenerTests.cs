using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Rockpedia.Application.Dashboard;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Api.Tests;

public sealed class DashboardPostgresListenerTests
{
    [Fact]
    public async Task CommittedChangesReachBothReplicasAndRollbackDoesNotPersist()
    {
        var connectionString = Environment.GetEnvironmentVariable("ROCKPEDIA_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(connectionString))
            return; // PostgreSQL is provisioned by CI.

        var databaseName = $"rockpedia_events_{Guid.CreateVersion7():N}";
        var database = new NpgsqlConnectionStringBuilder(connectionString) { Database = databaseName };
        await using var admin = new NpgsqlConnection(connectionString);
        await admin.OpenAsync();
        await using (var create = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", admin))
            await create.ExecuteNonQueryAsync();

        try
        {
            var options = new DbContextOptionsBuilder<CatalogDbContext>()
                .UseNpgsql(database.ConnectionString).Options;
            await using var db = new CatalogDbContext(options);
            await db.Database.EnsureCreatedAsync();
            var assembly = db.GetService<IMigrationsAssembly>();
            var migration = assembly.CreateMigration(
                assembly.Migrations["20261225120000_DashboardChangeOutbox"], db.Database.ProviderName!);
            foreach (var command in db.GetService<IMigrationsSqlGenerator>()
                         .Generate(migration.UpOperations, db.Model))
                await db.Database.ExecuteSqlRawAsync(command.CommandText);

            var first = new TestNotifier();
            var second = new TestNotifier();
            using var listener1 = new DashboardPostgresListener(database.ConnectionString, first,
                NullLogger<DashboardPostgresListener>.Instance);
            using var listener2 = new DashboardPostgresListener(database.ConnectionString, second,
                NullLogger<DashboardPostgresListener>.Instance);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            await listener1.StartAsync(timeout.Token);
            await listener2.StartAsync(timeout.Token);
            try
            {
                // Each listener signals once after LISTEN has been established.
                await first.NextAsync(timeout.Token);
                await second.NextAsync(timeout.Token);
                await using var connection = new NpgsqlConnection(database.ConnectionString);
                await connection.OpenAsync(timeout.Token);
                await using (var transaction = await connection.BeginTransactionAsync(timeout.Token))
                {
                    await using var update = new NpgsqlCommand(
                        "UPDATE ranking_threshold_tiers SET tier_order = tier_order", connection, transaction);
                    await update.ExecuteNonQueryAsync(timeout.Token);
                    await transaction.RollbackAsync(timeout.Token);
                }
                await using (var count = new NpgsqlCommand("SELECT count(*) FROM dashboard_change_outbox", connection))
                    Assert.Equal(0L, (long)(await count.ExecuteScalarAsync(timeout.Token))!);

                await using (var transaction = await connection.BeginTransactionAsync(timeout.Token))
                {
                    await using var update = new NpgsqlCommand(
                        "UPDATE ranking_threshold_tiers SET tier_order = tier_order; UPDATE genres SET id = id WHERE false",
                        connection, transaction);
                    await update.ExecuteNonQueryAsync(timeout.Token);
                    await transaction.CommitAsync(timeout.Token);
                }
                await first.NextAsync(timeout.Token);
                await second.NextAsync(timeout.Token);
                await using (var count = new NpgsqlCommand("SELECT count(*) FROM dashboard_change_outbox", connection))
                    Assert.Equal(1L, (long)(await count.ExecuteScalarAsync(timeout.Token))!);

                // A restarted listener invalidates its snapshot even if it missed
                // notifications while disconnected.
                await listener2.StopAsync(timeout.Token);
                await using (var update = new NpgsqlCommand("UPDATE genres SET id = id WHERE false", connection))
                    await update.ExecuteNonQueryAsync(timeout.Token);
                using var restarted = new DashboardPostgresListener(database.ConnectionString, second,
                    NullLogger<DashboardPostgresListener>.Instance);
                await restarted.StartAsync(timeout.Token);
                await second.NextAsync(timeout.Token);
                await restarted.StopAsync(timeout.Token);

                // Retention removes expired rows in bounded batches and preserves recent diagnostics.
                await using (var ageOldRow = new NpgsqlCommand(
                    "UPDATE dashboard_change_outbox SET occurred_at_utc = now() - interval '31 days'", connection))
                    await ageOldRow.ExecuteNonQueryAsync(timeout.Token);
                await using (var addRecentRow = new NpgsqlCommand("""
                    INSERT INTO dashboard_change_outbox (transaction_id, source_table, operation)
                    VALUES (-1, 'test', 'INSERT')
                    """, connection))
                    await addRecentRow.ExecuteNonQueryAsync(timeout.Token);

                var cleanup = new DashboardOutboxMaintenanceService(
                    database.ConnectionString,
                    new DashboardOutboxMaintenanceOptions(RetentionDays: 30, BatchSize: 100, MaxBatchesPerRun: 2),
                    NullLogger<DashboardOutboxMaintenanceService>.Instance);
                Assert.Equal(2, await cleanup.CleanupOnceAsync(timeout.Token));
                await using var remaining = new NpgsqlCommand(
                    "SELECT count(*) FROM dashboard_change_outbox", connection);
                Assert.Equal(1L, (long)(await remaining.ExecuteScalarAsync(timeout.Token))!);
            }
            finally
            {
                await listener1.StopAsync(CancellationToken.None);
                await listener2.StopAsync(CancellationToken.None);
            }
        }
        finally
        {
            await using var drop = new NpgsqlCommand($"DROP DATABASE \"{databaseName}\" WITH (FORCE)", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }

    private sealed class TestNotifier : IDashboardChangeNotifier
    {
        private readonly Channel<bool> _events = Channel.CreateUnbounded<bool>();
        public void NotifyDashboardChanged() => _events.Writer.TryWrite(true);
        public async Task NextAsync(CancellationToken token) => await _events.Reader.ReadAsync(token);
    }
}
