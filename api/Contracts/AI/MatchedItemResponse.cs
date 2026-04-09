namespace api.Contracts.AI;

public record MatchedItemResponse(
    int Id,
    string ItemId,
    string Parameter,
    int Intensity,
    string MatchText,
    string Reason,
    int JournalEntryId
);
