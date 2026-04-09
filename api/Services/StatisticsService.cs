using Microsoft.EntityFrameworkCore;
using api.Abstractions;
using api.Contracts.Statistics;
using api.Errors;
using api.Persistence;

namespace api.Services;

public class StatisticsService(
    ApplicationDbContext db,
    ILogger<StatisticsService> logger) : IStatisticsService
{
    private static readonly string[] AllParams = ["anx", "dep", "str", "slp", "soc", "cdt", "safe", "eng"];

    public async Task<Result<UserStatisticsResponse>> GetUserStatisticsAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var userExists = await db.Users.AnyAsync(u => u.Id == userId, cancellationToken);
        if (!userExists)
            return Result.Failure<UserStatisticsResponse>(UserErrors.NotFound);

        var entries = await db.JournalEntries
            .Where(e => e.UserId == userId)
            .Include(e => e.ParameterScores)
            .OrderBy(e => e.CreatedAt)
            .ToListAsync(cancellationToken);

        var snapshot = await db.UserParameterSnapshots
            .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);

        var currentScores = snapshot?.ToParametersDictionary()
            ?? AllParams.ToDictionary(p => p, _ => 0);

        var total         = entries.Count;
        var latestRisk    = entries.LastOrDefault()?.RiskLevel ?? "normal";
        var lastDate      = entries.LastOrDefault()?.CreatedAt;

        var riskDist = new RiskDistribution(
            Normal:   entries.Count(e => e.RiskLevel == "normal"),
            Elevated: entries.Count(e => e.RiskLevel == "elevated"),
            High:     entries.Count(e => e.RiskLevel == "high"),
            Crisis:   entries.Count(e => e.RiskLevel == "crisis")
        );

        var insights = BuildInsights(entries, currentScores);

        logger.LogInformation("Statistics retrieved for user {UserId}", userId);

        var stats = new UserStatisticsResponse(
            userId,
            total,
            latestRisk,
            lastDate,
            riskDist,
            currentScores,
            insights);

        return Result.Success(stats);
    }

    private static List<ParameterSummary> BuildInsights(
        List<Entities.JournalEntry> entries,
        Dictionary<string, int> currentScores)
    {
        // Pre-compute first-entry scores in a single pass to avoid O(N*8) lookups
        var firstEntryScores = entries.Count > 0
            ? entries[0].ParameterScores
                .ToDictionary(
                    ps => ps.Parameter.ToLowerInvariant(),
                    ps => ps.NewScore)
            : new Dictionary<string, int>();

        return AllParams.Select(param =>
        {
            var first   = firstEntryScores.TryGetValue(param, out var f) ? f : 0;
            var current = currentScores.TryGetValue(param, out var c)    ? c : 0;
            var delta   = current - first;
            var trend   = delta > 0 ? "up" : delta < 0 ? "down" : "stable";

            return new ParameterSummary(param, current, delta, trend);
        }).ToList();
    }
}
