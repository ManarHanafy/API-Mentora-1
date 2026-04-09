using System.Security.Cryptography;
using api.Contracts.Authentication;
using api.Persistence;
using api.Authentication;
using api.Abstractions;
using api.Errors;
using Microsoft.EntityFrameworkCore;

namespace api.Services;

public class AuthService(
    ApplicationDbContext db,
    IJwtProvider         jwtProvider,
    ILogger<AuthService> logger) : IAuthService
{
    private const int RefreshTokenExpiryDays = 14;

    // ── Login ─────────────────────────────────────────────────────────────────

    public async Task<Result<AuthResponse>> GetTokenAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        var user = await db.Users
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (user is null)
            return Result.Failure<AuthResponse>(UserErrors.InvalidCredentials);

        var validPassword = !string.IsNullOrEmpty(user.PasswordHash)
            && BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);

        if (!validPassword)
            return Result.Failure<AuthResponse>(UserErrors.InvalidCredentials);

        var (token, expiresIn) = jwtProvider.GenerateToken(user);
        var refreshToken       = GenerateRefreshToken();
        var refreshExpiry      = DateTime.UtcNow.AddDays(RefreshTokenExpiryDays);

        user.RefreshTokens.Add(new Entities.RefreshToken
        {
            Token     = refreshToken,
            ExpiresOn = refreshExpiry
        });

        user.LastLogin = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("User {UserId} authenticated successfully", user.Id);

        return Result.Success(new AuthResponse(
            user.Id.ToString(), user.Email,
            user.FirstName,     user.LastName,
            token,              expiresIn,
            refreshToken,       refreshExpiry));
    }

    // ── Refresh token ─────────────────────────────────────────────────────────

    public async Task<Result<AuthResponse>> GetRefreshTokenAsync(
        string token,
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        var userId = jwtProvider.ValidateToken(token);
        if (userId is null)
            return Result.Failure<AuthResponse>(UserErrors.InvalidJwtToken);

        if (!int.TryParse(userId, out var userIdInt))
            return Result.Failure<AuthResponse>(UserErrors.InvalidJwtToken);

        var user = await db.Users
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.Id == userIdInt, cancellationToken);

        if (user is null)
            return Result.Failure<AuthResponse>(UserErrors.InvalidJwtToken);

        var userRefreshToken = user.RefreshTokens
            .SingleOrDefault(rt => rt.Token == refreshToken && rt.IsActive);

        if (userRefreshToken is null)
            return Result.Failure<AuthResponse>(UserErrors.InvalidRefreshToken);

        // Revoke old token
        userRefreshToken.RevokedOn = DateTime.UtcNow;

        // Issue new pair
        var (newToken, expiresIn) = jwtProvider.GenerateToken(user);
        var newRefreshToken       = GenerateRefreshToken();
        var refreshExpiry         = DateTime.UtcNow.AddDays(RefreshTokenExpiryDays);

        user.RefreshTokens.Add(new Entities.RefreshToken
        {
            Token     = newRefreshToken,
            ExpiresOn = refreshExpiry
        });

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Refresh token rotated for user {UserId}", user.Id);

        return Result.Success(new AuthResponse(
            user.Id.ToString(), user.Email,
            user.FirstName,     user.LastName,
            newToken,           expiresIn,
            newRefreshToken,    refreshExpiry));
    }

    // ── Revoke refresh token ──────────────────────────────────────────────────

    public async Task<Result> RevokeRefreshTokenAsync(
        string token,
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        var userId = jwtProvider.ValidateToken(token);
        if (userId is null)
            return Result.Failure(UserErrors.InvalidJwtToken);

        if (!int.TryParse(userId, out var userIdInt))
            return Result.Failure(UserErrors.InvalidJwtToken);

        var user = await db.Users
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.Id == userIdInt, cancellationToken);

        if (user is null)
            return Result.Failure(UserErrors.InvalidJwtToken);

        var userRefreshToken = user.RefreshTokens
            .SingleOrDefault(rt => rt.Token == refreshToken && rt.IsActive);

        if (userRefreshToken is null)
            return Result.Failure(UserErrors.InvalidRefreshToken);

        userRefreshToken.RevokedOn = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Refresh token revoked for user {UserId}", user.Id);
        return Result.Success();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string GenerateRefreshToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
}
