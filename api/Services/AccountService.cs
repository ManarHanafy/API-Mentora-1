using Mapster;
using Microsoft.EntityFrameworkCore;
using api.Abstractions;
using api.Contracts.Account;
using api.Contracts.Users;
using api.Errors;
using api.Persistence;

namespace api.Services;

public class AccountService(
    ApplicationDbContext db,
    ILogger<AccountService> logger) : IAccountService
{
    public async Task<Result<UserResponse>> UpdateProfileAsync(
        int userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await db.Users
            .Include(u => u.ParameterSnapshot)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
            return Result.Failure<UserResponse>(UserErrors.NotFound);

        user.FirstName = request.FirstName.Trim();
        user.LastName  = request.LastName.Trim();
        user.Username  = request.Username.Trim();

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Profile updated for user {UserId}", userId);

        var count    = await db.JournalEntries.CountAsync(e => e.UserId == userId, cancellationToken);
        var response = user.Adapt<UserResponse>() with { TotalJournalEntries = count };
        return Result.Success(response);
    }

    public async Task<Result> ChangePasswordAsync(
        int userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await db.Users.FindAsync(new object[] { userId }, cancellationToken: cancellationToken);
        if (user is null)
            return Result.Failure(UserErrors.NotFound);

        var valid = !string.IsNullOrEmpty(user.PasswordHash)
                 && BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash);

        if (!valid)
            return Result.Failure(UserErrors.WrongPassword);

        user.PasswordHash      = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.PasswordChangedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Password changed for user {UserId}", userId);
        return Result.Success();
    }

    public async Task<Result> DeactivateAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await db.Users.FindAsync(new object[] { userId }, cancellationToken: cancellationToken);
        if (user is null)
            return Result.Failure(UserErrors.NotFound);

        user.IsActive = false;
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("User {UserId} deactivated", userId);
        return Result.Success();
    }
}
