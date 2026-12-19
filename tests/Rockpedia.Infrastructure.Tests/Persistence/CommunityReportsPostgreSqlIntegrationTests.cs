using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Community;
using Rockpedia.Infrastructure.Catalog;
using Npgsql;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests.Persistence;

/// <summary>
/// Exercises the actual migration chain and PostgreSQL constraints.
/// These tests are enabled in CI and can be run locally by setting
/// ROCKPEDIA_TEST_DB_CONNECTION_STRING to a PostgreSQL superuser connection.
/// </summary>
public sealed class CommunityReportsPostgreSqlIntegrationTests
{
    [PostgreSqlIntegrationFact]
    public async Task CommunityReportMigration_AppliesAndEnforcesDatabaseInvariants()
    {
        var configuredConnection = Environment.GetEnvironmentVariable(
            "ROCKPEDIA_TEST_DB_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(configuredConnection));

        var adminBuilder = new NpgsqlConnectionStringBuilder(configuredConnection)
        {
            Database = "postgres"
        };
        var databaseName = $"rockpedia_it_{Guid.NewGuid():N}";
        var testBuilder = new NpgsqlConnectionStringBuilder(configuredConnection)
        {
            Database = databaseName
        };

        await using var admin = new NpgsqlConnection(adminBuilder.ConnectionString);
        await admin.OpenAsync();
        await using (var create = new NpgsqlCommand(
            $"CREATE DATABASE \"{databaseName}\"", admin))
        {
            await create.ExecuteNonQueryAsync();
        }

        try
        {
            var options = new DbContextOptionsBuilder<CatalogDbContext>()
                .UseNpgsql(testBuilder.ConnectionString, npgsql =>
                    npgsql.MigrationsHistoryTable("__ef_migrations_history"))
                .Options;

            await using (var context = new CatalogDbContext(options))
            {
                await context.Database.MigrateAsync();
                var applied = await context.Database.GetAppliedMigrationsAsync();
                Assert.Contains(
                    "20261217190000_CommunityReportsAndModerationHistory", applied);
            }

            await using var connection = new NpgsqlConnection(testBuilder.ConnectionString);
            await connection.OpenAsync();

            await AssertCheckViolationAsync(connection, """
                INSERT INTO catalog_information_reports
                    (id, created_at_utc, updated_at_utc, reporter_user_id,
                     explanation, status, reason)
                VALUES
                    (gen_random_uuid(), now(), now(), gen_random_uuid(),
                     'missing target', 'submitted', 'other')
                """);

            await AssertCheckViolationAsync(connection, """
                INSERT INTO catalog_information_reports
                    (id, created_at_utc, updated_at_utc, reporter_user_id,
                     artist_id, person_id, explanation, status, reason)
                VALUES
                    (gen_random_uuid(), now(), now(), gen_random_uuid(),
                     gen_random_uuid(), gen_random_uuid(),
                     'multiple targets', 'submitted', 'other')
                """);

            await AssertCheckViolationAsync(connection, """
                INSERT INTO catalog_information_reports
                    (id, created_at_utc, updated_at_utc, reporter_user_id,
                     artist_id, explanation, status, reason, resolution_summary)
                VALUES
                    (gen_random_uuid(), now(), now(), gen_random_uuid(),
                     gen_random_uuid(), 'missing audit event', 'corrected',
                     'incorrect_information', 'corrected without audit')
                """);

            await AssertCheckViolationAsync(connection, """
                INSERT INTO catalog_information_reports
                    (id, created_at_utc, updated_at_utc, reporter_user_id,
                     artist_id, explanation, status, reason)
                VALUES
                    (gen_random_uuid(), now(), now(), gen_random_uuid(),
                     gen_random_uuid(), 'duplicate without link', 'duplicate',
                     'duplicate_record')
                """);

            await AssertCheckViolationAsync(connection, """
                INSERT INTO catalog_information_reports
                    (id, created_at_utc, updated_at_utc, reporter_user_id,
                     artist_id, explanation, status, reason)
                VALUES
                    (gen_random_uuid(), now(), now(), gen_random_uuid(),
                     gen_random_uuid(), 'resolved without summary',
                     'not_substantiated', 'incorrect_information')
                """);

            var triggerCount = await ScalarAsync<int>(connection, """
                SELECT count(*)::integer
                FROM pg_trigger
                WHERE NOT tgisinternal
                  AND tgname IN (
                    'tr_comment_moderation_actions_append_only',
                    'tr_comment_report_review_actions_append_only',
                    'tr_catalog_information_report_review_actions_append_only')
                """);
            Assert.Equal(3, triggerCount);

            var duplicateConstraint = await ScalarAsync<bool>(connection, """
                SELECT EXISTS (
                    SELECT 1
                    FROM pg_constraint
                    WHERE conname =
                        'fk_catalog_information_reports_catalog_information_reports_duplicate'
                      AND contype = 'f'
                      AND cardinality(conkey) = 3
                      AND cardinality(confkey) = 3)
                """);
            Assert.True(duplicateConstraint);
        }
        finally
        {
            await using var terminate = new NpgsqlCommand(
                "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = @database",
                admin);
            terminate.Parameters.AddWithValue("database", databaseName);
            await terminate.ExecuteNonQueryAsync();

            await using var drop = new NpgsqlCommand(
                $"DROP DATABASE IF EXISTS \"{databaseName}\"", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }

    [PostgreSqlIntegrationFact]
    public async Task ConcurrentReportReview_RejectsStaleUpdateWithoutAppendingAudit()
    {
        var configuredConnection = Environment.GetEnvironmentVariable(
            "ROCKPEDIA_TEST_DB_CONNECTION_STRING");
        Assert.False(string.IsNullOrWhiteSpace(configuredConnection));

        var adminBuilder = new NpgsqlConnectionStringBuilder(configuredConnection)
        {
            Database = "postgres"
        };
        var databaseName = $"rockpedia_concurrency_{Guid.NewGuid():N}";
        var testBuilder = new NpgsqlConnectionStringBuilder(configuredConnection)
        {
            Database = databaseName
        };

        await using var admin = new NpgsqlConnection(adminBuilder.ConnectionString);
        await admin.OpenAsync();
        await using (var create = new NpgsqlCommand(
            $"CREATE DATABASE \"{databaseName}\"", admin))
        {
            await create.ExecuteNonQueryAsync();
        }

        try
        {
            var options = new DbContextOptionsBuilder<CatalogDbContext>()
                .UseNpgsql(testBuilder.ConnectionString, npgsql =>
                    npgsql.MigrationsHistoryTable("__ef_migrations_history"))
                .Options;
            var now = DateTimeOffset.UtcNow;
            Guid reportId;

            await using (var seed = new CatalogDbContext(options))
            {
                await seed.Database.MigrateAsync();
                var user = LocalUser.Create(null, null, "Integration reporter", now);
                var artist = Artist.Create("Concurrency Test Artist", now);
                var report = CatalogInformationReport.Create(
                    user.Id,
                    CatalogReportTargetType.Artist,
                    artist.Id,
                    CatalogInformationReportReason.IncorrectInformation,
                    "name",
                    "The catalog name needs review.",
                    "Suggested name",
                    null,
                    now);
                seed.Users.Add(user);
                seed.Artists.Add(artist);
                seed.CatalogInformationReports.Add(report);
                await seed.SaveChangesAsync();
                reportId = report.Id;
            }

            await using var firstContext = new CatalogDbContext(options);
            await using var secondContext = new CatalogDbContext(options);
            var firstReport = await firstContext.CatalogInformationReports
                .SingleAsync(x => x.Id == reportId);
            var secondReport = await secondContext.CatalogInformationReports
                .SingleAsync(x => x.Id == reportId);

            firstReport.StartReview(now.AddMinutes(1));
            secondReport.StartReview(now.AddMinutes(2));

            var firstUnitOfWork = new CatalogUnitOfWork(firstContext);
            var secondUnitOfWork = new CatalogUnitOfWork(secondContext);

            await firstUnitOfWork.CommitAsync(
                ReviewAuditEntry(reportId, now.AddMinutes(1)),
                CancellationToken.None);

            await Assert.ThrowsAsync<ConcurrencyConflictException>(() =>
                secondUnitOfWork.CommitAsync(
                    ReviewAuditEntry(reportId, now.AddMinutes(2)),
                    CancellationToken.None));

            await using var verification = new CatalogDbContext(options);
            var persistedReport = await verification.CatalogInformationReports
                .AsNoTracking()
                .SingleAsync(x => x.Id == reportId);
            Assert.Equal(CatalogInformationReportStatus.UnderReview, persistedReport.Status);
            Assert.Equal(1, await verification.AuditEvents.CountAsync());
        }
        finally
        {
            await using var terminate = new NpgsqlCommand(
                "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = @database",
                admin);
            terminate.Parameters.AddWithValue("database", databaseName);
            await terminate.ExecuteNonQueryAsync();

            await using var drop = new NpgsqlCommand(
                $"DROP DATABASE IF EXISTS \"{databaseName}\"", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }

    private static AuditEntry ReviewAuditEntry(Guid reportId, DateTimeOffset occurredAt) =>
        new(
            ActorContext.Admin("integration-admin", Guid.CreateVersion7()),
            occurredAt,
            nameof(CatalogInformationReport),
            reportId,
            "review",
            BeforeJson: "{\\"status\\":\\"submitted\\"}",
            AfterJson: "{\\"status\\":\\"under_review\\"}",
            AuditOutcome.Succeeded,
            FailureReason: null);

    private static async Task AssertCheckViolationAsync(
        NpgsqlConnection connection,
        string sql)
    {
        var exception = await Assert.ThrowsAsync<PostgresException>(async () =>
        {
            await using var command = new NpgsqlCommand(sql, connection);
            await command.ExecuteNonQueryAsync();
        });

        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);
    }

    private static async Task<T> ScalarAsync<T>(
        NpgsqlConnection connection,
        string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync())!;
    }
}

public sealed class PostgreSqlIntegrationFactAttribute : FactAttribute
{
    public PostgreSqlIntegrationFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(
            Environment.GetEnvironmentVariable("ROCKPEDIA_TEST_DB_CONNECTION_STRING")))
        {
            Skip = "Requires ROCKPEDIA_TEST_DB_CONNECTION_STRING and a PostgreSQL server.";
        }
    }
}
