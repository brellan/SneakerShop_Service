using AutoMapper;
using SneakerShop.Application.Models;
using SneakerShop.WebHost.Requests;
using SneakerShop.WebHost.Responses;

namespace SneakerShop.WebHost.Mapping;

public sealed class PresentationProfile : Profile
{
    public PresentationProfile()
    {
        CreateMap<ProductFilterRequest, CatalogFilterModel>();
        CreateMap<CreateBrandRequest, CreateBrandModel>();
        CreateMap<CreateProductRequest, CreateProductModel>();
        CreateMap<CreateProductVariantRequest, CreateProductVariantModel>();
        CreateMap<CreateUserRequest, CreateUserModel>();
        CreateMap<AddCartItemRequest, CreateCartItemModel>();
        CreateMap<AddWishlistItemRequest, CreateWishlistItemModel>();

        CreateMap<BrandModel, BrandResponse>();
        CreateMap<ProductSummaryModel, ProductSummaryResponse>();
        CreateMap<ProductModel, ProductResponse>();
        CreateMap<ProductVariantModel, ProductVariantResponse>();
        CreateMap<UserModel, UserResponse>();
        CreateMap<CartItemModel, CartItemResponse>();
        CreateMap<CartTotalModel, CartTotalResponse>();
        CreateMap<CartModel, CartResponse>();
        CreateMap<WishlistItemModel, WishlistItemResponse>();
        CreateMap<WishlistModel, WishlistResponse>();
    }
}
