namespace api.Entities;

/// <summary>Journal entry domain model</summary>
public class JournalEntry : AuditableEntity
{
    public int      Id        { get; set; }
    public int      UserId    { get; set; }
    public string   Content   { get; set; } = string.Empty;

    /// <summary>Risk level: normal | elevated | high | crisis</summary>
    public string       RiskLevel { get; set; } = "normal";
    public List<string> Tags      { get; set; } = new();

    // Navigation properties
    public User?                            User              { get; set; }
    public ICollection<MatchedItem>         MatchedItems      { get; set; } = new List<MatchedItem>();
    public ICollection<ParameterScore>      ParameterScores   { get; set; } = new List<ParameterScore>();
    public ICollection<SuggestedExercise>   SuggestedExercises { get; set; } = new List<SuggestedExercise>();
}
