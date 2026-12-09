using Microsoft.EntityFrameworkCore;

namespace SneakerShop.WebHost.Helpers;

public static class MigrationManager
{
    public static async Task MigrateDatabaseAsync<T>(this IHost host) where T : DbContext
    {
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<T>();
        await context.Database.MigrateAsync();
    }
}
