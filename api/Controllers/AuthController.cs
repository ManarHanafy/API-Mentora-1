using Microsoft.AspNetCore.Authorization;
using api.Contracts.Authentication;

namespace api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController(IAuthService authService) : ControllerBase
{
    // ── POST /api/auth/login ──────────────────────────────────────────────────

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.GetTokenAsync(request.Email, request.Password, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblem();
    }

    // ── POST /api/auth/refresh ────────────────────────────────────────────────

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.GetRefreshTokenAsync(request.Token, request.RefreshToken, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblem();
    }

    // ── POST /api/auth/revoke-refresh-token ───────────────────────────────────

    [HttpPost("revoke-refresh-token")]
    [AllowAnonymous]
    public async Task<IActionResult> RevokeRefreshToken([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.RevokeRefreshTokenAsync(request.Token, request.RefreshToken, cancellationToken);
        return result.IsSuccess ? Ok() : result.ToProblem();
    }

    // ── GET /api/auth/status ──────────────────────────────────────────────────

    [HttpGet("status")]
    [Authorize]
    public IActionResult GetStatus()
    {
        var userId = User.FindFirst("sub")?.Value;
        var email  = User.FindFirst("email")?.Value;

        return Ok(new
        {
            isAuthenticated = User.Identity?.IsAuthenticated ?? false,
            userId,
            email,
            timestamp = DateTime.UtcNow
        });
    }

    // ── GET /api/auth/me ──────────────────────────────────────────────────────

    [HttpGet("me")]
    [Authorize]
    public IActionResult GetMe()
    {
        return Ok(new
        {
            userId    = User.FindFirst("sub")?.Value,
            email     = User.FindFirst("email")?.Value,
            firstName = User.FindFirst("given_name")?.Value,
            lastName  = User.FindFirst("family_name")?.Value,
            isAuthenticated = true
        });
    }
}
