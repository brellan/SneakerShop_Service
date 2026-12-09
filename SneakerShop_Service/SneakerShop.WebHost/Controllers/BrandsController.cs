using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using SneakerShop.Application.Models;
using SneakerShop.Application.Services.Abstractions;
using SneakerShop.WebHost.Requests;
using SneakerShop.WebHost.Responses;

namespace SneakerShop.WebHost.Controllers;

[ApiController]
[Route("api/brands")]
public sealed class BrandsController(ICatalogApplicationService catalog, IMapper mapper) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(BrandResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<BrandResponse>> Create(CreateBrandRequest request, CancellationToken cancellationToken)
    {
        var model = await catalog.CreateBrandAsync(mapper.Map<CreateBrandModel>(request), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, mapper.Map<BrandResponse>(model));
    }
}
