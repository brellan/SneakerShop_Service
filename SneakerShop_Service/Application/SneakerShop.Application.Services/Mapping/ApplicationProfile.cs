using AutoMapper;
using SneakerShop.Application.Models;
using SneakerShop.Domain.Entities;
using SneakerShop.ValueObjects;

namespace SneakerShop.Application.Services.Mapping;

public sealed class ApplicationProfile : Profile
{
    public ApplicationProfile()
    {
        CreateMap<CreateUserModel, User>()
            .ConvertUsing(model => new User(new Nickname(model.Nickname)));
        CreateMap<CreateBrandModel, Brand>()
            .ConvertUsing(model => new Brand(new BrandName(model.Name), new LogoUrl(model.LogoUrl), new Description(model.Description)));

        CreateMap<string, ProductName>().ConvertUsing(value => new ProductName(value));
        CreateMap<string, Description>().ConvertUsing(value => new Description(value));
        CreateMap<string, ImageUrl>().ConvertUsing(value => new ImageUrl(value));
        CreateMap<string, Color>().ConvertUsing(value => new Color(value));
        CreateMap<string, Sku>().ConvertUsing(value => new Sku(value));
        CreateMap<decimal, Price>().ConvertUsing(value => new Price(value));
        CreateMap<float, Size>().ConvertUsing(value => new Size(value));
        CreateMap<int, StockQuantity>().ConvertUsing(value => new StockQuantity(value));
        CreateMap<int, Quantity>().ConvertUsing(value => new Quantity(value));

        CreateMap<User, UserModel>()
            .ForCtorParam(nameof(UserModel.Nickname), opt => opt.MapFrom(user => user.Nickname.Value));
        CreateMap<Brand, BrandModel>()
            .ForCtorParam(nameof(BrandModel.Name), opt => opt.MapFrom(brand => brand.Name.Value))
            .ForCtorParam(nameof(BrandModel.LogoUrl), opt => opt.MapFrom(brand => brand.LogoUrl.Value))
            .ForCtorParam(nameof(BrandModel.Description), opt => opt.MapFrom(brand => brand.Description.Value));

        CreateMap<Product, ProductSummaryModel>()
            .ForCtorParam(nameof(ProductSummaryModel.BrandId), opt => opt.MapFrom(product => product.Brand.Id))
            .ForCtorParam(nameof(ProductSummaryModel.BrandName), opt => opt.MapFrom(product => product.Brand.Name.Value))
            .ForCtorParam(nameof(ProductSummaryModel.Name), opt => opt.MapFrom(product => product.ProductName.Value))
            .ForCtorParam(nameof(ProductSummaryModel.BasePrice), opt => opt.MapFrom(product => product.BasePrice.Value))
            .ForCtorParam(nameof(ProductSummaryModel.MainImageUrl), opt => opt.MapFrom(product => product.MainImageUrl.Value));
        CreateMap<Product, ProductModel>()
            .ForCtorParam(nameof(ProductModel.Name), opt => opt.MapFrom(product => product.ProductName.Value))
            .ForCtorParam(nameof(ProductModel.Description), opt => opt.MapFrom(product => product.Description.Value))
            .ForCtorParam(nameof(ProductModel.BasePrice), opt => opt.MapFrom(product => product.BasePrice.Value))
            .ForCtorParam(nameof(ProductModel.MainImageUrl), opt => opt.MapFrom(product => product.MainImageUrl.Value));
        CreateMap<ProductVariant, ProductVariantModel>()
            .ForCtorParam(nameof(ProductVariantModel.ProductId), opt => opt.MapFrom(variant => variant.Product.Id))
            .ForCtorParam(nameof(ProductVariantModel.Size), opt => opt.MapFrom(variant => variant.Size.Value))
            .ForCtorParam(nameof(ProductVariantModel.Color), opt => opt.MapFrom(variant => variant.Color.Value))
            .ForCtorParam(nameof(ProductVariantModel.Sku), opt => opt.MapFrom(variant => variant.Sku.Value))
            .ForCtorParam(nameof(ProductVariantModel.QuantityInStock), opt => opt.MapFrom(variant => variant.QuantityInStock.Value));

        CreateMap<CartItem, CartItemModel>()
            .ForCtorParam(nameof(CartItemModel.ProductId), opt => opt.MapFrom(item => item.ProductVariant.Product.Id))
            .ForCtorParam(nameof(CartItemModel.VariantId), opt => opt.MapFrom(item => item.ProductVariant.Id))
            .ForCtorParam(nameof(CartItemModel.ProductName), opt => opt.MapFrom(item => item.ProductName.Value))
            .ForCtorParam(nameof(CartItemModel.Size), opt => opt.MapFrom(item => item.Size.Value))
            .ForCtorParam(nameof(CartItemModel.Color), opt => opt.MapFrom(item => item.Color.Value))
            .ForCtorParam(nameof(CartItemModel.PriceAtAdd), opt => opt.MapFrom(item => item.PriceAtAdd.Value))
            .ForCtorParam(nameof(CartItemModel.Currency), opt => opt.MapFrom(item => item.ProductVariant.Product.Currency))
            .ForCtorParam(nameof(CartItemModel.Quantity), opt => opt.MapFrom(item => item.Quantity.Value))
            .ForCtorParam(nameof(CartItemModel.TotalPrice), opt => opt.MapFrom(item => item.GetTotalPrice()));
        CreateMap<Cart, CartModel>()
            .ForCtorParam(nameof(CartModel.UserId), opt => opt.MapFrom(cart => cart.User.Id))
            .ForCtorParam(nameof(CartModel.Totals), opt => opt.MapFrom(cart => cart.Items
                .GroupBy(item => item.ProductVariant.Product.Currency)
                .OrderBy(group => group.Key)
                .Select(group => new CartTotalModel(group.Key, group.Sum(item => item.GetTotalPrice())))
                .ToArray()));

        CreateMap<WishlistItem, WishlistItemModel>()
            .ForCtorParam(nameof(WishlistItemModel.Variant), opt => opt.MapFrom(item => item.ProductVariant));
        CreateMap<Wishlist, WishlistModel>()
            .ForCtorParam(nameof(WishlistModel.UserId), opt => opt.MapFrom(wishlist => wishlist.User.Id));
    }
}
