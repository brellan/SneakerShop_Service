using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Npgsql;
using SneakerShop.Infrastructure.EntityFramework;
using Xunit;

namespace SneakerShop.WebHost.Tests;

public sealed class PostgreSqlFactAttribute : FactAttribute
{
    public PostgreSqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ApiFixture.ConnectionVariable)))
            Skip = $"Set {ApiFixture.ConnectionVariable} to run against a temporary PostgreSQL database.";
    }
}

public sealed class ApiFixture : IAsyncLifetime
{
    public const string ConnectionVariable = "SNEAKERSHOP_TEST_POSTGRES";

    private string? _connectionString;
    private ApiFactory? _factory;

    public HttpClient Client { get; private set; } = null!;

    public Task InitializeAsync()
    {
        var configuredServer = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(configuredServer))
            return Task.CompletedTask;

        _connectionString = new NpgsqlConnectionStringBuilder(configuredServer)
        {
            Database = $"sneakershop_http_tests_{Guid.NewGuid():N}",
            Pooling = false
        }.ConnectionString;

        _factory = new ApiFactory(_connectionString);
        Client = _factory.CreateClient();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        if (_factory is null)
            return;

        try
        {
            await _factory.DisposeAsync();
        }
        finally
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(_connectionString).Options;
            await using var database = new ApplicationDbContext(options);
            await database.Database.EnsureDeletedAsync();
        }
    }

    private sealed class ApiFactory(string connectionString) : WebApplicationFactory<Program>
    {
        protected override IHost CreateHost(IHostBuilder builder)
        {
            builder.ConfigureHostConfiguration(configuration => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:ApplicationDbContext"] = connectionString
            }));
            return base.CreateHost(builder);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
            => builder.UseEnvironment("Development");
    }
}
