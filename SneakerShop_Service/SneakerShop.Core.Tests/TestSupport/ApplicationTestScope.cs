using Microsoft.Extensions.DependencyInjection;
using SneakerShop.Application.Services;

namespace SneakerShop.Core.Tests.TestSupport;

internal sealed class ApplicationTestScope : IDisposable
{
    private readonly ServiceProvider _provider;
    private readonly IServiceScope _scope;

    internal ApplicationTestScope(Action<IServiceCollection> registerRepositories)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        registerRepositories(services);
        services.AddSneakerShopApplication();
        _provider = services.BuildServiceProvider(validateScopes: true);
        _scope = _provider.CreateScope();
    }

    internal T Get<T>() where T : notnull => _scope.ServiceProvider.GetRequiredService<T>();

    public void Dispose()
    {
        _scope.Dispose();
        _provider.Dispose();
    }
}
