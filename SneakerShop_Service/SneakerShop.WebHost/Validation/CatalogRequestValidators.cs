using FluentValidation;
using SneakerShop.ValueObjects.Validators;
using SneakerShop.WebHost.Requests;

namespace SneakerShop.WebHost.Validation;

public sealed class ProductFilterRequestValidator : AbstractValidator<ProductFilterRequest>
{
    public ProductFilterRequestValidator()
    {
        RuleFor(request => request.BrandId).NotEqual(Guid.Empty);

        RuleFor(request => request.Size)
            .InclusiveBetween(SizeValidator.MIN_SIZE, SizeValidator.MAX_SIZE)
            .Must(size => size is null || float.IsFinite(size.Value))
            .WithMessage("Size must be finite.");

        RuleFor(request => request.MinPrice).GreaterThanOrEqualTo(0m);
        RuleFor(request => request.MaxPrice)
            .GreaterThanOrEqualTo(0m)
            .GreaterThanOrEqualTo(request => request.MinPrice)
            .When(request => request.MinPrice.HasValue, ApplyConditionTo.CurrentValidator);
        RuleFor(request => request.Currency).IsInEnum();
    }
}

public sealed class CreateBrandRequestValidator : AbstractValidator<CreateBrandRequest>
{
    public CreateBrandRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(BrandNameValidator.MAX_LENGTH);
        RuleFor(request => request.Description).NotEmpty().MaximumLength(DescriptionValidator.MAX_LENGTH);
        RuleFor(request => request.LogoUrl)
            .MaximumLength(LogoUrlValidator.MAX_LENGTH)
            .Must(CatalogUrl.IsHttpUrl).WithMessage("Logo URL must be an absolute HTTP or HTTPS URL.");
    }
}

public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(request => request.BrandId).NotEmpty();
        RuleFor(request => request.Name).NotEmpty().MaximumLength(ProductNameValidator.MAX_LENGTH);
        RuleFor(request => request.Description).NotEmpty().MaximumLength(DescriptionValidator.MAX_LENGTH);
        RuleFor(request => request.BasePrice).GreaterThan(0m).PrecisionScale(18, 2, ignoreTrailingZeros: true);
        RuleFor(request => request.Currency).NotNull().IsInEnum();
        RuleFor(request => request.MainImageUrl)
            .MaximumLength(ImageUrlValidator.MAX_LENGTH)
            .Must(CatalogUrl.IsHttpUrl).WithMessage("Main image URL must be an absolute HTTP or HTTPS URL.");
    }
}

public sealed class CreateProductVariantRequestValidator : AbstractValidator<CreateProductVariantRequest>
{
    public CreateProductVariantRequestValidator()
    {
        RuleFor(request => request.Size)
            .InclusiveBetween(SizeValidator.MIN_SIZE, SizeValidator.MAX_SIZE)
            .Must(float.IsFinite).WithMessage("Size must be finite.");
        RuleFor(request => request.Color).NotEmpty().MaximumLength(ColorValidator.MAX_LENGTH);
        RuleFor(request => request.Sku).NotEmpty().MaximumLength(SkuValidator.MAX_LENGTH);
        RuleFor(request => request.QuantityInStock)
            .NotNull().InclusiveBetween(StockQuantityValidator.MIN_STOCK, StockQuantityValidator.MAX_STOCK);
        RuleForEach(request => request.AdditionalImages)
            .MaximumLength(ImageUrlValidator.MAX_LENGTH)
            .Must(CatalogUrl.IsHttpUrl).WithMessage("Image URL must be an absolute HTTP or HTTPS URL.");
    }
}

internal static class CatalogUrl
{
    public static bool IsHttpUrl(string? value)
        => Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
           (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
