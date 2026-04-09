using Microsoft.AspNetCore.Authorization;
using api.Abstractions;
using api.Contracts.Account;
using api.Extensions;

namespace api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class AccountController(IAccountService accountService, IUserService userService) : ControllerBase
{
    // ── GET /api/account/profile ──────────────────────────────────────────────

    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized(new { error = "Invalid token claims." });

        var user = await userService.GetByIdAsync(userId.Value, cancellationToken);
        return user is null
            ? NotFound(new { error = "User not found." })
            : Ok(user);
    }

    // ── PUT /api/account/profile ──────────────────────────────────────────────

    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile(
        [FromBody] UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized(new { error = "Invalid token claims." });

        var result = await accountService.UpdateProfileAsync(userId.Value, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblem();
    }

    // ── PUT /api/account/password ─────────────────────────────────────────────

    [HttpPut("password")]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized(new { error = "Invalid token claims." });

        var result = await accountService.ChangePasswordAsync(userId.Value, request, cancellationToken);
        return result.IsSuccess ? NoContent() : result.ToProblem();
    }

    // ── DELETE /api/account ───────────────────────────────────────────────────

    [HttpDelete]
    public async Task<IActionResult> Deactivate(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized(new { error = "Invalid token claims." });

        var result = await accountService.DeactivateAsync(userId.Value, cancellationToken);
        return result.IsSuccess ? NoContent() : result.ToProblem();
    }
}
