using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using SneakerShop.Application.Models;
using SneakerShop.Application.Services.Abstractions;
using SneakerShop.WebHost.Requests;
using SneakerShop.WebHost.Responses;

namespace SneakerShop.WebHost.Controllers;

[ApiController]
[Route("api/users/{userId:guid}/wishlist")]
public sealed class WishlistController(IWishlistApplicationService wishlist, IMapper mapper) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(WishlistResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<WishlistResponse>> Get(Guid userId, CancellationToken cancellationToken)
    {
        var model = await wishlist.GetAsync(userId, cancellationToken);
        if (model is null)
            return NotFound();

        return Ok(mapper.Map<WishlistResponse>(model));
    }

    [HttpPost("items")]
    [ProducesResponseType(typeof(WishlistItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<WishlistItemResponse>> Add(
        Guid userId, AddWishlistItemRequest request, CancellationToken cancellationToken)
    {
        var model = await wishlist.AddAsync(userId, mapper.Map<CreateWishlistItemModel>(request), cancellationToken);
        return Ok(mapper.Map<WishlistItemResponse>(model));
    }

    [HttpDelete("items/{itemId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Remove(Guid userId, Guid itemId, CancellationToken cancellationToken)
    {
        await wishlist.RemoveAsync(userId, itemId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("items")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Clear(Guid userId, CancellationToken cancellationToken)
    {
        await wishlist.ClearAsync(userId, cancellationToken);
        return NoContent();
    }
}
