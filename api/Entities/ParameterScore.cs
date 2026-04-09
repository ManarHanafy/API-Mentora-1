namespace api.Entities;

/// <summary>Score change for one parameter after a journal entry is analysed</summary>
public class ParameterScore
{
    public int    Id             { get; set; }
    public int    JournalEntryId { get; set; }

    /// <summary>Parameter code: anx, dep, str, slp, soc, cdt, safe, eng</summary>
    public string Parameter { get; set; } = string.Empty;

    /// <summary>Signed change applied to the previous score (can be negative)</summary>
    public int    Delta    { get; set; }

    /// <summary>Resulting score after applying delta (0–20)</summary>
    public int    NewScore { get; set; }

    // Navigation property
    public JournalEntry? JournalEntry { get; set; }
}
