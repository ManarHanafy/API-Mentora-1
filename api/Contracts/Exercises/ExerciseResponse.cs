namespace api.Contracts.Exercises;

public record ExerciseResponse(
    int Id,
    string Name,
    string Description,
    string Parameter,
    string Level
);
