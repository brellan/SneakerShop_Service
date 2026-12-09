using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using SneakerShop.Application.Models;
using SneakerShop.Application.Services.Abstractions;
using SneakerShop.WebHost.Requests;
using SneakerShop.WebHost.Responses;

namespace SneakerShop.WebHost.Controllers;

[ApiController]
[Route("api/users/{userId:guid}/cart")]
public sealed class CartController(ICartApplicationService cart, IMapper mapper) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<CartResponse>> Get(Guid userId, CancellationToken cancellationToken)
    {
        var model = await cart.GetAsync(userId, cancellationToken);
        if (model is null)
            return NotFound();

        return Ok(mapper.Map<CartResponse>(model));
    }

    [HttpPost("items")]
    [ProducesResponseType(typeof(CartItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<CartItemResponse>> Add(
        Guid userId, AddCartItemRequest request, CancellationToken cancellationToken)
    {
        var model = await cart.AddAsync(userId, mapper.Map<CreateCartItemModel>(request), cancellationToken);
        return Ok(mapper.Map<CartItemResponse>(model));
    }

    [HttpDelete("items/{itemId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Remove(Guid userId, Guid itemId, CancellationToken cancellationToken)
    {
        await cart.RemoveAsync(userId, itemId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("items")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Clear(Guid userId, CancellationToken cancellationToken)
    {
        await cart.ClearAsync(userId, cancellationToken);
        return NoContent();
    }
}
