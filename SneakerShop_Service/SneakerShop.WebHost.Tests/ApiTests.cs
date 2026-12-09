using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace SneakerShop.WebHost.Tests;

[Trait("Category", "PostgreSql")]
public sealed class ApiTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private const string SidePhoto = "https://example.com/side.jpg";

    [PostgreSqlFact]
    public async Task CatalogReturnsOnlyMatchingProductsAndIncludesVariantDetails()
    {
        var sample = await CreateProductAsync();
        var products = await fixture.Client.GetFromJsonAsync<JsonElement>(
            $"/api/products?brandId={sample.BrandId}&size=42.5&minPrice=6990&maxPrice=6990&currency=RUB");

        Assert.Equal(sample.ProductId, Assert.Single(products.EnumerateArray()).GetProperty("id").GetGuid());
        var unavailableSize = await fixture.Client.GetFromJsonAsync<JsonElement>(
            $"/api/products?brandId={sample.BrandId}&size=41");
        Assert.Empty(unavailableSize.EnumerateArray());

        var card = await fixture.Client.GetFromJsonAsync<JsonElement>($"/api/products/{sample.ProductId}");
        var variant = Assert.Single(card.GetProperty("variants").EnumerateArray());
        Assert.Equal(sample.VariantId, variant.GetProperty("id").GetGuid());
        Assert.Equal(3, variant.GetProperty("quantityInStock").GetInt32());
        Assert.Equal(SidePhoto, Assert.Single(variant.GetProperty("additionalImages").EnumerateArray()).GetString());
    }

    [PostgreSqlFact]
    public async Task CartMergesLinesRejectsOversellingAndSupportsRemoveAndClear()
    {
        var sample = await CreateProductAsync();
        var userId = await CreateUserAsync();
        var otherUserId = await CreateUserAsync();
        var items = $"/api/users/{userId}/cart/items";

        var first = await PostAsync(items, new { variantId = sample.VariantId, quantity = 2 }, HttpStatusCode.OK);
        var firstId = first.GetProperty("id").GetGuid();
        var second = await PostAsync(items, new { variantId = sample.VariantId }, HttpStatusCode.OK);
        Assert.Equal(firstId, second.GetProperty("id").GetGuid());

        using var tooMany = await fixture.Client.PostAsJsonAsync(items, new { variantId = sample.VariantId });
        await AssertProblemAsync(tooMany, HttpStatusCode.Conflict);
        using var otherUserDelete = await fixture.Client.DeleteAsync($"/api/users/{otherUserId}/cart/items/{firstId}");
        await AssertProblemAsync(otherUserDelete, HttpStatusCode.NotFound);

        var cart = await fixture.Client.GetFromJsonAsync<JsonElement>($"/api/users/{userId}/cart");
        Assert.Equal(3, Assert.Single(cart.GetProperty("items").EnumerateArray()).GetProperty("quantity").GetInt32());
        var total = Assert.Single(cart.GetProperty("totals").EnumerateArray());
        Assert.Equal(20970m, total.GetProperty("amount").GetDecimal());
        Assert.Equal("RUB", total.GetProperty("currency").GetString());

        using var deleted = await fixture.Client.DeleteAsync($"{items}/{firstId}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        await PostAsync(items, new { variantId = sample.VariantId }, HttpStatusCode.OK);
        using var cleared = await fixture.Client.DeleteAsync(items);
        Assert.Equal(HttpStatusCode.NoContent, cleared.StatusCode);
        var empty = await fixture.Client.GetFromJsonAsync<JsonElement>($"/api/users/{userId}/cart");
        Assert.Empty(empty.GetProperty("items").EnumerateArray());
    }

    [PostgreSqlFact]
    public async Task WishlistIsIdempotentAndMissingItemsReturnNotFound()
    {
        var sample = await CreateProductAsync();
        var userId = await CreateUserAsync();
        var items = $"/api/users/{userId}/wishlist/items";

        var first = await PostAsync(items, new { variantId = sample.VariantId }, HttpStatusCode.OK);
        var firstId = first.GetProperty("id").GetGuid();
        var second = await PostAsync(items, new { variantId = sample.VariantId }, HttpStatusCode.OK);
        Assert.Equal(firstId, second.GetProperty("id").GetGuid());
        var wishlist = await fixture.Client.GetFromJsonAsync<JsonElement>($"/api/users/{userId}/wishlist");
        Assert.Single(wishlist.GetProperty("items").EnumerateArray());

        using var missing = await fixture.Client.DeleteAsync($"{items}/{Guid.NewGuid()}");
        await AssertProblemAsync(missing, HttpStatusCode.NotFound);
        using var removed = await fixture.Client.DeleteAsync($"{items}/{firstId}");
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        await PostAsync(items, new { variantId = sample.VariantId }, HttpStatusCode.OK);
        using var cleared = await fixture.Client.DeleteAsync(items);
        Assert.Equal(HttpStatusCode.NoContent, cleared.StatusCode);
        var empty = await fixture.Client.GetFromJsonAsync<JsonElement>($"/api/users/{userId}/wishlist");
        Assert.Empty(empty.GetProperty("items").EnumerateArray());
    }

    [PostgreSqlFact]
    public async Task InvalidRequestsReturnFieldErrorsAndMissingResourcesReturnProblems()
    {
        using var invalidBody = await fixture.Client.PostAsJsonAsync("/api/users", new { nickname = "x" });
        var bodyErrors = await AssertProblemAsync(invalidBody, HttpStatusCode.BadRequest);
        Assert.NotEmpty(bodyErrors.GetProperty("errors").GetProperty("nickname").EnumerateArray());

        using var invalidQuery = await fixture.Client.GetAsync("/api/products?minPrice=7000&maxPrice=6000");
        var queryErrors = await AssertProblemAsync(invalidQuery, HttpStatusCode.BadRequest);
        var errors = queryErrors.GetProperty("errors");
        Assert.True(errors.TryGetProperty("maxPrice", out var maxPrice), queryErrors.ToString());
        Assert.NotEmpty(maxPrice.EnumerateArray());

        using var missingProduct = await fixture.Client.GetAsync($"/api/products/{Guid.NewGuid()}");
        await AssertProblemAsync(missingProduct, HttpStatusCode.NotFound);

        using var missingBrand = await fixture.Client.PostAsJsonAsync("/api/products", new
        {
            brandId = Guid.NewGuid(), name = "Road Runner", description = "Running shoes", basePrice = 6990m,
            currency = "RUB", mainImageUrl = "https://example.com/main.jpg"
        });
        await AssertProblemAsync(missingBrand, HttpStatusCode.NotFound);
    }

    [PostgreSqlFact]
    public async Task SwaggerDocumentsTypedResponsesAndStatusCodes()
    {
        var swagger = await fixture.Client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
        var paths = swagger.GetProperty("paths");
        var responses = paths.GetProperty("/api/products/{productId}").GetProperty("get").GetProperty("responses");
        var schema = responses.GetProperty("200").GetProperty("content").GetProperty("application/json").GetProperty("schema");
        Assert.Equal("#/components/schemas/ProductResponse", schema.GetProperty("$ref").GetString());
        Assert.True(responses.GetProperty("404").GetProperty("content").TryGetProperty("application/problem+json", out _));
        var cart = paths.GetProperty("/api/users/{userId}/cart/items").GetProperty("post").GetProperty("responses");
        foreach (var status in new[] { "200", "400", "404", "409" })
            Assert.True(cart.TryGetProperty(status, out _), $"Swagger is missing HTTP {status}.");
    }

    [PostgreSqlFact]
    public async Task CartReturnsAValidationProblemWhenCombinedQuantityExceedsItsLimit()
    {
        var sample = await CreateProductAsync(stock: 120);
        var userId = await CreateUserAsync();
        var items = $"/api/users/{userId}/cart/items";

        await PostAsync(items, new { variantId = sample.VariantId, quantity = 99 }, HttpStatusCode.OK);
        using var response = await fixture.Client.PostAsJsonAsync(items, new { variantId = sample.VariantId });
        var problem = await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.NotEmpty(problem.GetProperty("errors").GetProperty("request").EnumerateArray());
    }

    private async Task<Guid> CreateUserAsync()
    {
        var user = await PostAsync("/api/users", new { nickname = "ApiTester" }, HttpStatusCode.Created, checkLocation: true);
        return user.GetProperty("id").GetGuid();
    }

    private async Task<(Guid BrandId, Guid ProductId, Guid VariantId)> CreateProductAsync(int stock = 3)
    {
        var brand = await PostAsync("/api/brands", new
        {
            name = "Running", logoUrl = "https://example.com/logo.jpg", description = "Running shoes"
        }, HttpStatusCode.Created);
        var brandId = brand.GetProperty("id").GetGuid();
        var product = await PostAsync("/api/products", new
        {
            brandId, name = "Road Runner", description = "Running shoes", basePrice = 6990m,
            currency = "RUB", mainImageUrl = "https://example.com/main.jpg"
        }, HttpStatusCode.Created, checkLocation: true);
        var productId = product.GetProperty("id").GetGuid();
        var variant = await PostAsync($"/api/products/{productId}/variants", new
        {
            size = 42.5, color = "Black", sku = "RUN-425", quantityInStock = stock, additionalImages = new[] { SidePhoto }
        }, HttpStatusCode.Created, checkLocation: true);
        return (brandId, productId, variant.GetProperty("id").GetGuid());
    }

    private async Task<JsonElement> PostAsync(string path, object request, HttpStatusCode status, bool checkLocation = false)
    {
        using var response = await fixture.Client.PostAsJsonAsync(path, request);
        Assert.Equal(status, response.StatusCode);
        if (checkLocation)
        {
            Assert.NotNull(response.Headers.Location);
            using var linked = await fixture.Client.GetAsync(response.Headers.Location);
            Assert.Equal(HttpStatusCode.OK, linked.StatusCode);
        }

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<JsonElement> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)status, problem.GetProperty("status").GetInt32());
        return problem;
    }
}
