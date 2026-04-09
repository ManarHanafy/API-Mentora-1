using Microsoft.AspNetCore.Authorization;
using api.Extensions;

namespace api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class UsersController(IUserService userService) : ControllerBase
{
    [HttpGet("me")]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
            return Unauthorized(new { error = "Invalid token claims." });

        var user = await userService.GetByIdAsync(userId.Value, cancellationToken);
        return user is null ? NotFound(new { error = $"User {userId} not found." }) : Ok(user);
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        var (result, error) = await userService.CreateAsync(request, cancellationToken);

        if (error is not null)
            return BadRequest(new { error });

        return CreatedAtAction(nameof(GetMe), result);
    }

    [HttpGet("parameters")]
    public async Task<IActionResult> GetParameters(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
            return Unauthorized(new { error = "Invalid token claims." });

        var result = await userService.GetParametersAsync(userId.Value, cancellationToken);
        return result is null ? NotFound(new { error = "User not found." }) : Ok(result);
    }
}
