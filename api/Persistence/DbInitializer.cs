using Microsoft.EntityFrameworkCore;

namespace api.Persistence;

/// <summary>
/// Called once at startup — applies any pending EF Core migrations automatically.
/// Safe to run on every start: if the DB is already up to date, it's a no-op.
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, ILogger logger)
    {
        try
        {
            using var scope = services.CreateScope();
            var db      = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            // ✅ FIXED: Only apply migrations, don't drop the database
            // This preserves existing data

            logger.LogInformation("Checking for pending migrations...");

            // Ensure database exists
            await db.Database.EnsureCreatedAsync();

            // Apply any pending migrations
            var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
            if (pending.Count > 0)
            {
                logger.LogInformation("Applying {Count} pending migration(s): {Names}",
                    pending.Count, string.Join(", ", pending));
                await db.Database.MigrateAsync();
            }
            else
            {
                logger.LogInformation("Database is up to date — no migrations to apply.");
            }

            logger.LogInformation("✓ Database ready. Data will be preserved.");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "⚠ Database initialisation warning — app will still start.");
        }
    }

    /// <summary>
    /// ONLY call this method if you want to reset the database to a clean state.
    /// This will DELETE all existing data. Use with caution!
    /// </summary>
    public static async Task ResetDatabaseAsync(IServiceProvider services, ILogger logger)
    {
        try
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            logger.LogWarning("⚠ DROPPING DATABASE - ALL DATA WILL BE LOST");

            await db.Database.EnsureDeletedAsync();
            logger.LogInformation("Database dropped.");

            logger.LogInformation("Creating new database...");
            await db.Database.EnsureCreatedAsync();

            logger.LogInformation("Applying migrations...");
            await db.Database.MigrateAsync();

            logger.LogInformation("✓ Database reset complete - fresh start.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error resetting database");
            throw;
        }
    }
}
