using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using SneakerShop.Core.Tests.TestSupport;
using SneakerShop.Domain.Entities;
using SneakerShop.Infrastructure.EntityFramework;
using SneakerShop.Infrastructure.EntityFramework.RepositoriesEF;
using SneakerShop.ValueObjects;
using Xunit;

namespace SneakerShop.Core.Tests.Infrastructure;

public sealed class MigrationTests
{
    private const string InitialMigration = "20260526155336_InitialCreate";
    private const string UniqueCartMigration = "20261129100530_EnforceSingleCartPerUser";

    [Fact]
    public void EfModelHasNoPendingChangesAndDoesNotLogSensitiveDataByDefault()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql().Options;
        using var context = new ApplicationDbContext(options);

        Assert.False(context.Database.HasPendingModelChanges());
        Assert.False(context.GetService<ILoggingOptions>().IsSensitiveDataLoggingEnabled);
    }

    [PostgreSqlFact]
    [Trait("Category", "PostgreSql")]
    public async Task UpgradePreservesExistingRowsAndUserRepositoryLoadsBothRelationships()
    {
        await using var database = await PostgreSqlDatabase.CreateAsync(InitialMigration);
        var user = new User(new Nickname("Runner"));
        var cart = new Cart(user);
        var wishlist = new Wishlist(user);
        var userWithoutLists = new User(new Nickname("Visitor"));
        await using (var setup = database.OpenContext())
        {
            setup.AddRange(user, cart, wishlist, userWithoutLists);
            await setup.SaveChangesAsync();
            await setup.Database.MigrateAsync();
        }

        await using var context = database.OpenContext();
        Assert.Contains(UniqueCartMigration, await context.Database.GetAppliedMigrationsAsync());
        var repository = new UserRepository(context);

        var byId = Assert.IsType<User>(await repository.GetByIdAsync(user.Id, CancellationToken.None));
        Assert.Equal(cart.Id, byId.Cart?.Id);
        Assert.Equal(wishlist.Id, byId.Wishlist?.Id);

        context.ChangeTracker.Clear();
        var byNickname = Assert.IsType<User>(await repository.GetUserByUsernameAsync("Runner", CancellationToken.None));
        Assert.Equal(user.Id, byNickname.Id);
        Assert.Equal(cart.Id, byNickname.Cart?.Id);
        Assert.Equal(wishlist.Id, byNickname.Wishlist?.Id);

        var legacy = Assert.IsType<User>(await repository.GetByIdAsync(userWithoutLists.Id, CancellationToken.None));
        Assert.Null(legacy.Cart);
        Assert.Null(legacy.Wishlist);
    }

    [PostgreSqlFact]
    [Trait("Category", "PostgreSql")]
    public async Task DatabaseRejectsASecondCartAndRollbackRestoresTheOriginalIndex()
    {
        await using var database = await PostgreSqlDatabase.CreateAsync();
        await using var context = database.OpenContext();
        var owner = new User(new Nickname("Runner"));
        context.AddRange(owner, new Cart(owner));
        await context.SaveChangesAsync();

        var error = await Assert.ThrowsAsync<PostgresException>(() => InsertCartAsync(context, owner.Id));
        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
        Assert.Equal("IX_Carts_UserId", error.ConstraintName);
        Assert.Equal(1, await context.Carts.CountAsync());

        await context.GetService<IMigrator>().MigrateAsync(InitialMigration);
        await InsertCartAsync(context, owner.Id);
        Assert.Equal(2, await context.Carts.CountAsync());
    }

    [PostgreSqlFact]
    [Trait("Category", "PostgreSql")]
    public async Task UpgradeWithDuplicateCartsPreservesBothRowsAndMigrationHistory()
    {
        await using var database = await PostgreSqlDatabase.CreateAsync(InitialMigration);
        await using var context = database.OpenContext();
        var owner = new User(new Nickname("Runner"));
        context.Users.Add(owner);
        await context.SaveChangesAsync();
        await InsertCartAsync(context, owner.Id);
        await InsertCartAsync(context, owner.Id);

        var error = await Assert.ThrowsAsync<PostgresException>(() => context.Database.MigrateAsync());

        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
        Assert.Contains("Resolve duplicate carts", error.Hint ?? string.Empty);
        Assert.Equal(2, await context.Carts.CountAsync());
        Assert.Equal(InitialMigration, Assert.Single(await context.Database.GetAppliedMigrationsAsync()));
    }

    private static Task<int> InsertCartAsync(ApplicationDbContext context, Guid userId)
        => context.Database.ExecuteSqlInterpolatedAsync(
            $"""INSERT INTO "Carts" ("Id", "UserId") VALUES ({Guid.NewGuid()}, {userId})""");
}
