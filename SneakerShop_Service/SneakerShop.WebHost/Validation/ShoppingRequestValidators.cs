using FluentValidation;
using SneakerShop.ValueObjects.Validators;
using SneakerShop.WebHost.Requests;

namespace SneakerShop.WebHost.Validation;

public sealed class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(request => request.Nickname)
            .NotEmpty().Length(NicknameValidator.MIN_LENGTH, NicknameValidator.MAX_LENGTH);
    }
}

public sealed class AddCartItemRequestValidator : AbstractValidator<AddCartItemRequest>
{
    public AddCartItemRequestValidator()
    {
        RuleFor(request => request.VariantId).NotEmpty();
        RuleFor(request => request.Quantity)
            .InclusiveBetween(QuantityValidator.MIN_QUANTITY, QuantityValidator.MAX_QUANTITY);
    }
}

public sealed class AddWishlistItemRequestValidator : AbstractValidator<AddWishlistItemRequest>
{
    public AddWishlistItemRequestValidator()
    {
        RuleFor(request => request.VariantId).NotEmpty();
    }
}
