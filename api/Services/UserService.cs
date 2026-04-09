using Mapster;
using Microsoft.EntityFrameworkCore;
using api.Persistence;
using api.Entities;
using api.Contracts.Users;
using BCrypt.Net;

namespace api.Services;

public class UserService(ApplicationDbContext db, ILogger<UserService> logger) : IUserService
{
    public async Task<(UserResponse? response, string? error)> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var email         = request.Email.Trim().ToLowerInvariant();
            var passwordHash  = BCrypt.Net.BCrypt.HashPassword(request.Password);

            var exists = await db.Users.AnyAsync(u => u.Email == email, cancellationToken);
            if (exists)
                return (null, $"Email '{email}' is already taken.");

            var user = new User
            {
                Username          = request.Username.Trim(),
                Email             = email,
                FirstName         = request.FirstName.Trim(),
                LastName          = request.LastName.Trim(),
                PasswordHash      = passwordHash,
                CreatedAt         = DateTime.UtcNow,
                PasswordChangedAt = DateTime.UtcNow
            };

            db.Users.Add(user);
            await db.SaveChangesAsync(cancellationToken);

            var snapshot = new UserParameterSnapshot
            {
                UserId    = user.Id,
                UpdatedAt = DateTime.UtcNow
            };

            db.UserParameterSnapshots.Add(snapshot);
            await db.SaveChangesAsync(cancellationToken);

            user.ParameterSnapshot = snapshot;

            var response = user.Adapt<UserResponse>() with { TotalJournalEntries = 0 };

            logger.LogInformation("User {UserId} created successfully", user.Id);
            return (response, null);
        }
        catch (OperationCanceledException ex)
        {
            logger.LogWarning(ex, "User creation cancelled");
            return (null, "Request was cancelled.");
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Database error creating user");
            return (null, "A database error occurred while creating the user.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error creating user");
            return (null, "An unexpected error occurred while creating the user.");
        }
    }

    public async Task<UserResponse?> GetByIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await db.Users
            .Include(u => u.ParameterSnapshot)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null) return null;

        var count    = await db.JournalEntries.CountAsync(e => e.UserId == userId, cancellationToken);
        var response = user.Adapt<UserResponse>() with { TotalJournalEntries = count };

        logger.LogInformation("Retrieved user {UserId}", userId);
        return response;
    }

    public async Task<IReadOnlyList<UserResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var users = await db.Users
            .Include(u => u.ParameterSnapshot)
            .ToListAsync(cancellationToken);

        var result = new List<UserResponse>(users.Count);
        foreach (var user in users)
        {
            var count    = await db.JournalEntries.CountAsync(e => e.UserId == user.Id, cancellationToken);
            var response = user.Adapt<UserResponse>() with { TotalJournalEntries = count };
            result.Add(response);
        }

        logger.LogInformation("Retrieved {Count} users", result.Count);
        return result;
    }

    public async Task<UserParametersResponse?> GetParametersAsync(int userId, CancellationToken cancellationToken = default)
    {
        var snapshot = await db.UserParameterSnapshots
            .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);

        if (snapshot is null) return null;

        return new UserParametersResponse(
            snapshot.UserId,
            new ParameterValues(snapshot.Anx, snapshot.Dep, snapshot.Str, snapshot.Slp,
                                snapshot.Soc, snapshot.Cdt, snapshot.Safe, snapshot.Eng),
            snapshot.UpdatedAt,
            snapshot.LatestJournalEntryId
        );
    }
}
