using Microsoft.Extensions.DependencyInjection;
using Moq;
using SneakerShop.Application.Services.Abstractions;
using SneakerShop.Core.Tests.TestSupport;
using SneakerShop.Domain.Entities;
using SneakerShop.Domain.Repositories.Abstractions;
using Xunit;

namespace SneakerShop.Core.Tests.Application;

public sealed class UserUseCaseTests : IDisposable
{
    private readonly Mock<IShoppingRepository> _repository = new(MockBehavior.Strict);
    private readonly ApplicationTestScope _scope;
    private readonly IUserApplicationService _sut;

    public UserUseCaseTests()
    {
        _scope = new ApplicationTestScope(services => services.AddSingleton(_repository.Object));
        _sut = _scope.Get<IUserApplicationService>();
    }

    [Fact]
    public async Task CreateAsync_ValidNickname_SavesTheUserAndItsListsTogether()
    {
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        _repository.Setup(repository => repository.AddUserAsync(It.IsAny<User>(), It.IsAny<Cart>(), It.IsAny<Wishlist>(), token))
            .Returns(Task.CompletedTask);

        var created = await _sut.CreateAsync(new("Runner"), token);

        Assert.Equal("Runner", created.Nickname);
        _repository.Verify(repository => repository.AddUserAsync(
            It.Is<User>(user => user.Id == created.Id && user.Nickname.Value == "Runner"),
            It.Is<Cart>(cart => cart.User.Id == created.Id && cart.Items.Count == 0),
            It.Is<Wishlist>(wishlist => wishlist.User.Id == created.Id && wishlist.Items.Count == 0), token), Times.Once());
    }

    [Fact]
    public async Task CreateAsync_SaveFails_PropagatesTheFailure()
    {
        var failure = new TimeoutException("Repository is unavailable.");
        _repository.Setup(repository => repository.AddUserAsync(It.IsAny<User>(), It.IsAny<Cart>(), It.IsAny<Wishlist>(), CancellationToken.None))
            .ThrowsAsync(failure);

        Assert.Same(failure, await Assert.ThrowsAsync<TimeoutException>(() => _sut.CreateAsync(new("Runner"))));
    }

    [Fact]
    public async Task GetAsync_UnknownUser_ReturnsNull()
    {
        var userId = Guid.NewGuid();
        _repository.Setup(repository => repository.FindUserAsync(userId, CancellationToken.None)).ReturnsAsync((User?)null);

        Assert.Null(await _sut.GetAsync(userId));
    }

    public void Dispose() => _scope.Dispose();
}
