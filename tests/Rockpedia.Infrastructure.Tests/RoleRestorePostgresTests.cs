using Microsoft.EntityFrameworkCore;
using Npgsql;
using Rockpedia.Application.Common;
using Rockpedia.Application.Roles;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

/// <summary>
/// Exercises role and alias restore conflicts against PostgreSQL's real
/// partial unique indexes. InMemory coverage remains useful for handler
/// behavior, but is not evidence for relational uniqueness.
/// </summary>
public sealed class RoleRestorePostgresTests
{
    [Fact]
    public async Task RestoreRoleAndAliasRejectLiveCollisionsOnPostgres()
    {
        var baseConnectionString =
            Environment.GetEnvironmentVariable("ROCKPEDIA_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(baseConnectionString))
            return; // The GitHub Actions test job provisions PostgreSQL.

        var databaseName = $"rockpedia_role_restore_{Guid.CreateVersion7():N}";
        var adminConnectionString =
            new NpgsqlConnectionStringBuilder(baseConnectionString).ConnectionString;
        var databaseConnectionString =
            new NpgsqlConnectionStringBuilder(baseConnectionString)
            {
                Database = databaseName
            }.ConnectionString;

        await using (var admin = new NpgsqlConnection(adminConnectionString))
        {
            await admin.OpenAsync();
            await using var create = new NpgsqlCommand(
                $"CREATE DATABASE \"{databaseName}\"", admin);
            await create.ExecuteNonQueryAsync();
        }

        try
        {
            var options = new DbContextOptionsBuilder<CatalogDbContext>()
                .UseNpgsql(databaseConnectionString)
                .Options;
            await using var db = new CatalogDbContext(options);
            await db.Database.EnsureCreatedAsync();

            var actor = ActorContext.Admin(
                "postgres-role-restore-test", Guid.CreateVersion7());
            var store = new RoleStore(db);
            var commands = new RoleCommandHandlers(
                store, new CatalogUnitOfWork(db), TimeProvider.System);

            var deletedRole = await commands.HandleAsync(
                new CreateRoleCommand(
                    actor, "Postgres Restore Role", "performance", null, 900),
                CancellationToken.None);
            Assert.True(deletedRole.IsSuccess);

            var deleteRole = await commands.HandleAsync(
                new SoftDeleteRoleCommand(actor, deletedRole.Value!.Id),
                CancellationToken.None);
            Assert.True(deleteRole.IsSuccess);

            var replacementRole = await commands.HandleAsync(
                new CreateRoleCommand(
                    actor, "Postgres Restore Role", "performance", null, 901),
                CancellationToken.None);
            Assert.True(replacementRole.IsSuccess);

            var roleConflict = await commands.HandleAsync(
                new RestoreRoleCommand(actor, deletedRole.Value.Id),
                CancellationToken.None);
            Assert.Equal(UseCaseStatus.Conflict, roleConflict.Status);

            // Alias uniqueness is scoped to one Role, so keep its parent
            // live and create the replacement under that same parent.
            var aliasOwner = await commands.HandleAsync(
                new CreateRoleCommand(
                    actor, "Postgres Alias Owner", "performance", null, 903),
                CancellationToken.None);
            Assert.True(aliasOwner.IsSuccess);

            var deletedAlias = await commands.HandleAsync(
                new AddRoleAliasCommand(
                    actor, aliasOwner.Value!.Id, "Postgres Restore Alias", null),
                CancellationToken.None);
            Assert.True(deletedAlias.IsSuccess);

            var deleteAlias = await commands.HandleAsync(
                new SoftDeleteRoleAliasCommand(actor, deletedAlias.Value!.Id),
                CancellationToken.None);
            Assert.True(deleteAlias.IsSuccess);

            var replacementAlias = await commands.HandleAsync(
                new AddRoleAliasCommand(
                    actor, aliasOwner.Value.Id, "Postgres Restore Alias", null),
                CancellationToken.None);
            Assert.True(replacementAlias.IsSuccess);

            var aliasConflict = await commands.HandleAsync(
                new RestoreRoleAliasCommand(actor, deletedAlias.Value.Id),
                CancellationToken.None);
            Assert.Equal(UseCaseStatus.Conflict, aliasConflict.Status);

            // Prove the database itself rejects duplicate live canonical
            // names, independently of the use-case preflight checks.
            const string duplicateRoleSql = """
                INSERT INTO roles
                    (id, canonical_name, normalized_canonical_name, slug, category,
                     description, display_order, is_active, is_deleted,
                     created_at_utc, updated_at_utc)
                VALUES
                    ({0}, 'Postgres Restore Role', 'postgres restore role',
                     'postgres-restore-role', 'performance', NULL, 902,
                     true, false, now(), now())
                """;
            var databaseConstraint = await Assert.ThrowsAsync<PostgresException>(
                () => db.Database.ExecuteSqlRawAsync(
                    duplicateRoleSql, Guid.CreateVersion7()));
            Assert.Equal(PostgresErrorCodes.UniqueViolation, databaseConstraint.SqlState);
        }
        finally
        {
            await using var admin = new NpgsqlConnection(adminConnectionString);
            await admin.OpenAsync();
            await using var terminate = new NpgsqlCommand(
                "SELECT pg_terminate_backend(pid) FROM pg_stat_activity " +
                "WHERE datname = @database AND pid <> pg_backend_pid()", admin);
            terminate.Parameters.AddWithValue("database", databaseName);
            await terminate.ExecuteNonQueryAsync();
            await using var drop = new NpgsqlCommand(
                $"DROP DATABASE IF EXISTS \"{databaseName}\"", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }
}
