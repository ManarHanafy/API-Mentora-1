namespace api.Contracts.Users;

public record UserResponse(
    int Id,
    string Username,
    string Email,
    string FirstName,
    string LastName,
    DateTime CreatedAt,
    int TotalJournalEntries,
    Dictionary<string, int>? Parameters,
    DateTime? ParametersUpdatedAt
);
