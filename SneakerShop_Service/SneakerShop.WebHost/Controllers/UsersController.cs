using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using SneakerShop.Application.Models;
using SneakerShop.Application.Services.Abstractions;
using SneakerShop.WebHost.Requests;
using SneakerShop.WebHost.Responses;

namespace SneakerShop.WebHost.Controllers;

[ApiController]
[Route("api/users")]
public sealed class UsersController(IUserApplicationService users, IMapper mapper) : ControllerBase
{
    [HttpGet("{userId:guid}")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<UserResponse>> GetById(Guid userId, CancellationToken cancellationToken)
    {
        var model = await users.GetAsync(userId, cancellationToken);
        if (model is null)
            return NotFound();

        return Ok(mapper.Map<UserResponse>(model));
    }

    [HttpPost]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<UserResponse>> Create(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var model = await users.CreateAsync(mapper.Map<CreateUserModel>(request), cancellationToken);
        var response = mapper.Map<UserResponse>(model);
        return CreatedAtAction(nameof(GetById), new { userId = response.Id }, response);
    }
}
