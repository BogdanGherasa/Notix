using System.Security.Claims;

namespace Notix.Api.Security.Authorization;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user)
    {
        string? value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (value == null)
        {
            throw new InvalidOperationException("The current user is not logged in.");
        }

        return int.Parse(value);
    }
}
