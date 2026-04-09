namespace api.Entities;

/// <summary>A phrase extracted from journal text that maps to a mental health parameter</summary>
public class MatchedItem
{
    public int    Id             { get; set; }
    public int    JournalEntryId { get; set; }

    /// <summary>Item bank reference, e.g., "ANX2"</summary>
    public string ItemId    { get; set; } = string.Empty;

    /// <summary>Parameter code: anx, dep, str, slp, soc, cdt, safe, eng</summary>
    public string Parameter { get; set; } = string.Empty;

    /// <summary>Severity scale: 0–3</summary>
    public int    Intensity { get; set; }

    /// <summary>The matched text from journal content</summary>
    public string MatchText { get; set; } = string.Empty;

    /// <summary>Explanation of why this text matched</summary>
    public string Reason    { get; set; } = string.Empty;

    // Navigation property
    public JournalEntry? JournalEntry { get; set; }
}
