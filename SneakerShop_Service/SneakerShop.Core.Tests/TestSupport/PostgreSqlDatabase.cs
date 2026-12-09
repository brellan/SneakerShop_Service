using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using SneakerShop.Infrastructure.EntityFramework;
using Xunit;

namespace SneakerShop.Core.Tests.TestSupport;

public sealed class PostgreSqlFactAttribute : FactAttribute
{
    public PostgreSqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(PostgreSqlDatabase.ConnectionVariable)))
            Skip = $"Set {PostgreSqlDatabase.ConnectionVariable} to enable PostgreSQL integration tests.";
    }
}

internal sealed class PostgreSqlDatabase : IAsyncDisposable
{
    internal const string ConnectionVariable = "SNEAKERSHOP_TEST_POSTGRES";

    internal string ConnectionString { get; }

    private PostgreSqlDatabase(string connectionString) => ConnectionString = connectionString;

    internal static async Task<PostgreSqlDatabase> CreateAsync(string? targetMigration = null)
    {
        var configuredServer = Environment.GetEnvironmentVariable(ConnectionVariable);
        var connection = new NpgsqlConnectionStringBuilder(configuredServer)
        {
            Database = $"sneakershop_core_tests_{Guid.NewGuid():N}",
            Pooling = false
        };
        var database = new PostgreSqlDatabase(connection.ConnectionString);

        await using var context = database.OpenContext();
        await context.GetService<IRelationalDatabaseCreator>().CreateAsync();
        try
        {
            await context.GetService<IMigrator>().MigrateAsync(targetMigration);
            return database;
        }
        catch
        {
            await database.DisposeAsync();
            throw;
        }
    }

    internal ApplicationDbContext OpenContext()
        => new(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(ConnectionString).Options);

    public async ValueTask DisposeAsync()
    {
        await using var context = OpenContext();
        await context.Database.EnsureDeletedAsync();
    }
}
