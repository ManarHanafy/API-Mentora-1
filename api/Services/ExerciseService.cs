using Mapster;
using Microsoft.EntityFrameworkCore;
using api.Persistence;
using api.Contracts.Exercises;

namespace api.Services;

public class ExerciseService(ApplicationDbContext db) : IExerciseService
{
    private static readonly HashSet<string> ValidParameters =
        new(StringComparer.OrdinalIgnoreCase) { "anx", "dep", "str", "slp", "soc", "cdt", "safe", "eng" };

    public async Task<IEnumerable<ExerciseResponse>> GetAllAsync(string? parameter, CancellationToken cancellationToken = default)
    {
        var exercises = await db.Exercises.Where(e => e.IsActive).ToListAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(parameter))
        {
            var p = parameter.Trim().ToUpperInvariant();
            exercises = exercises.Where(e => e.ApplicableParameters.Contains(p)).ToList();
        }

        return exercises.Adapt<List<ExerciseResponse>>();
    }

    public async Task<ExerciseResponse?> GetByIdAsync(int exerciseId, CancellationToken cancellationToken = default)
    {
        var exercise = await db.Exercises.FindAsync(new object[] { exerciseId }, cancellationToken: cancellationToken);
        return exercise?.Adapt<ExerciseResponse>();
    }

    public static bool IsValidParameter(string parameter) =>
        ValidParameters.Contains(parameter);
}
