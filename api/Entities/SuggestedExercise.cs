namespace api.Entities;

/// <summary>Links a recommended exercise to a journal entry</summary>
public class SuggestedExercise
{
    public int    Id             { get; set; }
    public int    JournalEntryId { get; set; }
    public int    ExerciseId     { get; set; }

    /// <summary>Parameter code that triggered this recommendation</summary>
    public string Parameter      { get; set; } = string.Empty;

    /// <summary>Score range that triggered recommendation, e.g., "10-15"</summary>
    public string ScoreRange { get; set; } = string.Empty;

    // Navigation properties
    public JournalEntry? JournalEntry { get; set; }
    public Exercise?     Exercise     { get; set; }
}
