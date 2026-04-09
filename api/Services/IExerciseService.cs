using api.Contracts.Exercises;

namespace api.Services;

public interface IExerciseService
{
    Task<IEnumerable<ExerciseResponse>> GetAllAsync(string? parameter, CancellationToken cancellationToken = default);
    Task<ExerciseResponse?> GetByIdAsync(int exerciseId, CancellationToken cancellationToken = default);
}
