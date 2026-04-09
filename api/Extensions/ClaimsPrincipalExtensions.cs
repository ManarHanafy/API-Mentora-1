using System.Security.Claims;

namespace api.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Extracts the integer user ID from the "sub" claim.
    /// Returns null if the claim is missing or cannot be parsed.
    /// </summary>
    public static int? GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirst("sub")?.Value
                 ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return int.TryParse(value, out var id) ? id : null;
    }
}
