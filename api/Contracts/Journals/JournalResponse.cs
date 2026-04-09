namespace api.Contracts.Journals;

using api.Contracts.Exercises;
using api.Contracts.AI;

public record JournalResponse(
    int Id,
    int UserId,
    string Content,
    DateTime CreatedAt,
    string RiskLevel,
    List<string> Tags,
    List<MatchedItemResponse> MatchedItems,
    Dictionary<string, int> Deltas,
    Dictionary<string, int> NewScores,
    List<SuggestedExerciseResponse> SuggestedExercises
);
