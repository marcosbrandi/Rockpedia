using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Common;
using Rockpedia.Application.Roles;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

public sealed class RoleRestoreIntegrationTests
{
    private static readonly ActorContext Admin =
        ActorContext.Admin("admin-1", Guid.CreateVersion7());

    private static CatalogDbContext CreateContext() => new(
        new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.CreateVersion7().ToString())
            .Options);

    [Fact]
    public async Task DeletedRolesCanBeListedAndRestoreRejectsCanonicalCollision()
    {
        await using var dbContext = CreateContext();
        await dbContext.Database.EnsureCreatedAsync();
        var store = new RoleStore(dbContext);
        var commands = new RoleCommandHandlers(
            store, new CatalogUnitOfWork(dbContext), TimeProvider.System);
        var queries = new RoleQueryHandlers(store);

        var deleted = await commands.HandleAsync(
            new CreateRoleCommand(Admin, "Restorable role", "performance", null, 0),
            CancellationToken.None);
        Assert.True(deleted.IsSuccess);
        await commands.HandleAsync(
            new SoftDeleteRoleCommand(Admin, deleted.Value!.Id), CancellationToken.None);

        var hidden = await queries.HandleAsync(
            new ListRolesQuery(Admin), CancellationToken.None);
        Assert.DoesNotContain(hidden.Value!, item => item.Id == deleted.Value.Id);

        var includingDeleted = await queries.HandleAsync(
            new ListRolesQuery(Admin, IncludeDeleted: true), CancellationToken.None);
        Assert.Contains(includingDeleted.Value!, item =>
            item.Id == deleted.Value.Id && item.IsDeleted);

        var replacement = await commands.HandleAsync(
            new CreateRoleCommand(Admin, "Restorable role", "performance", null, 1),
            CancellationToken.None);
        Assert.True(replacement.IsSuccess);

        var conflict = await commands.HandleAsync(
            new RestoreRoleCommand(Admin, deleted.Value.Id), CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, conflict.Status);
    }

    [Fact]
    public async Task DeletedRoleAliasesCanBeListedAndRestoreRejectsDuplicateAlias()
    {
        await using var dbContext = CreateContext();
        await dbContext.Database.EnsureCreatedAsync();
        var store = new RoleStore(dbContext);
        var commands = new RoleCommandHandlers(
            store, new CatalogUnitOfWork(dbContext), TimeProvider.System);
        var queries = new RoleQueryHandlers(store);

        var role = await commands.HandleAsync(
            new CreateRoleCommand(Admin, "Alias role", "performance", null, 0),
            CancellationToken.None);
        Assert.True(role.IsSuccess);

        var oldAlias = await commands.HandleAsync(
            new AddRoleAliasCommand(Admin, role.Value!.Id, "Alt role", null),
            CancellationToken.None);
        Assert.True(oldAlias.IsSuccess);
        await commands.HandleAsync(
            new SoftDeleteRoleAliasCommand(Admin, oldAlias.Value!.Id),
            CancellationToken.None);

        var replacementAlias = await commands.HandleAsync(
            new AddRoleAliasCommand(Admin, role.Value.Id, "Alt role", null),
            CancellationToken.None);
        Assert.True(replacementAlias.IsSuccess);

        var hidden = await queries.HandleAsync(
            new ListRoleAliasesQuery(Admin, role.Value.Id), CancellationToken.None);
        Assert.DoesNotContain(hidden.Value!, item => item.Id == oldAlias.Value.Id);

        var includingDeleted = await queries.HandleAsync(
            new ListRoleAliasesQuery(Admin, role.Value.Id, IncludeDeleted: true),
            CancellationToken.None);
        Assert.Contains(includingDeleted.Value!, item =>
            item.Id == oldAlias.Value.Id && item.IsDeleted);

        var conflict = await commands.HandleAsync(
            new RestoreRoleAliasCommand(Admin, oldAlias.Value.Id), CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, conflict.Status);
    }
}
