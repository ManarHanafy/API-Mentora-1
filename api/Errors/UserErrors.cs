using api.Abstractions;

namespace api.Errors;

public static class UserErrors
{
    public static readonly Error NotFound = new(
        "User.NotFound",
        "User not found.",
        StatusCodes.Status404NotFound);

    public static readonly Error DuplicateEmail = new(
        "User.DuplicateEmail",
        "A user with this email already exists.",
        StatusCodes.Status409Conflict);

    /// <summary>Returned when email/password is wrong at login. HTTP 400 matches reference repo.</summary>
    public static readonly Error InvalidCredentials = new(
        "User.InvalidCredentials",
        "Invalid email or password.",
        StatusCodes.Status400BadRequest);

    public static readonly Error InvalidJwtToken = new(
        "User.InvalidJwtToken",
        "The provided JWT token is invalid.",
        StatusCodes.Status401Unauthorized);

    public static readonly Error InvalidRefreshToken = new(
        "User.InvalidRefreshToken",
        "The provided refresh token is invalid or has expired.",
        StatusCodes.Status401Unauthorized);

    public static readonly Error WrongPassword = new(
        "User.WrongPassword",
        "Current password is incorrect.",
        StatusCodes.Status400BadRequest);
}
