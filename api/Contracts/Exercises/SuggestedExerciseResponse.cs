namespace api.Contracts.Exercises;

public record SuggestedExerciseResponse(
    int ExerciseId,
    string Parameter,
    string Level
);
