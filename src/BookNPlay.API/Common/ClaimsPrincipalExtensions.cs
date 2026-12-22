using System.Security.Claims;

namespace BookNPlay.API.Common;

public static class ClaimsPrincipalExtensions
{
    /// <summary>The logged-in user's id from the JWT "sub" claim, or null.</summary>
    public static Guid? GetUserId(this ClaimsPrincipal user)
        => Guid.TryParse(user.FindFirst("sub")?.Value, out var id) ? id : null;
}