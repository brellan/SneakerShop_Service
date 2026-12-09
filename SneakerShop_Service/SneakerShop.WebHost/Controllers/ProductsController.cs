using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using SneakerShop.Application.Models;
using SneakerShop.Application.Services.Abstractions;
using SneakerShop.WebHost.Requests;
using SneakerShop.WebHost.Responses;

namespace SneakerShop.WebHost.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(ICatalogApplicationService catalog, IMapper mapper) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ProductSummaryResponse[]), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<ProductSummaryResponse[]>> List(
        [FromQuery] ProductFilterRequest request, CancellationToken cancellationToken)
    {
        var models = await catalog.ListAsync(mapper.Map<CatalogFilterModel>(request), cancellationToken);
        return Ok(mapper.Map<ProductSummaryResponse[]>(models));
    }

    [HttpGet("{productId:guid}")]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ProductResponse>> GetById(Guid productId, CancellationToken cancellationToken)
    {
        var model = await catalog.GetAsync(productId, cancellationToken);
        if (model is null)
            return NotFound();

        return Ok(mapper.Map<ProductResponse>(model));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ProductResponse>> Create(CreateProductRequest request, CancellationToken cancellationToken)
    {
        var model = await catalog.CreateProductAsync(mapper.Map<CreateProductModel>(request), cancellationToken);
        var response = mapper.Map<ProductResponse>(model);
        return CreatedAtAction(nameof(GetById), new { productId = response.Id }, response);
    }

    [HttpGet("{productId:guid}/variants/{variantId:guid}")]
    [ProducesResponseType(typeof(ProductVariantResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ProductVariantResponse>> GetVariant(
        Guid productId, Guid variantId, CancellationToken cancellationToken)
    {
        var product = await catalog.GetAsync(productId, cancellationToken);
        var variant = product?.Variants.FirstOrDefault(item => item.Id == variantId);
        if (variant is null)
            return NotFound();

        return Ok(mapper.Map<ProductVariantResponse>(variant));
    }

    [HttpPost("{productId:guid}/variants")]
    [ProducesResponseType(typeof(ProductVariantResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<ProductVariantResponse>> CreateVariant(
        Guid productId, CreateProductVariantRequest request, CancellationToken cancellationToken)
    {
        var model = mapper.Map<CreateProductVariantModel>(request with { ProductId = productId });
        var variant = await catalog.CreateVariantAsync(model, cancellationToken);
        var response = mapper.Map<ProductVariantResponse>(variant);
        return CreatedAtAction(nameof(GetVariant), new { productId, variantId = response.Id }, response);
    }
}
