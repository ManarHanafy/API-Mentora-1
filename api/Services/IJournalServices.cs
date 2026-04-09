using api.Contracts.Journals;

namespace api.Services;

public interface IJournalService
{
    Task<JournalResponse> SubmitAsync(int userId, SubmitJournalRequest request, CancellationToken cancellationToken = default);
    Task<JournalResponse?> GetByIdAsync(int journalEntryId, CancellationToken cancellationToken = default);
    Task<IEnumerable<JournalSummaryResponse>> GetHistoryAsync(int userId, CancellationToken cancellationToken = default);
    Task<JournalResponse?> UpdateAsync(int journalEntryId, UpdateJournalRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int journalEntryId, CancellationToken cancellationToken = default);
}

public interface IAIService
{
    Task<AIAnalysisResult> AnalyseAsync(string journalText, Dictionary<string, int> currentScores, CancellationToken cancellationToken = default);
}

public class AIAnalysisResult
{
    public string                     RiskLevel          { get; set; } = "normal";
    public List<string>               Tags               { get; set; } = new();
    public List<AIMatchedItem>        MatchedItems       { get; set; } = new();
    public Dictionary<string, int>    Deltas             { get; set; } = new();
    public Dictionary<string, int>    NewScores          { get; set; } = new();
    public List<AIExerciseSuggestion> SuggestedExercises { get; set; } = new();
}

public class AIMatchedItem
{
    public string ItemId    { get; set; } = string.Empty;
    public string Parameter { get; set; } = string.Empty;
    public int    Intensity { get; set; }
    public string MatchText { get; set; } = string.Empty;
    public string Reason    { get; set; } = string.Empty;
}

public class AIExerciseSuggestion
{
    public int    ExerciseId { get; set; }
    public string Parameter  { get; set; } = string.Empty;
    public string ScoreRange { get; set; } = string.Empty;
}
