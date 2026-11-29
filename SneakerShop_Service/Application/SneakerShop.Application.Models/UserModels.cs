namespace SneakerShop.Application.Models;

public sealed record CreateUserModel(string Nickname);

public sealed record UserModel(Guid Id, string Nickname);
