using System.Security.Claims;
using Notix.Api.Models.Enums;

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

    public static int? GetUserIdOrNull(this ClaimsPrincipal user)
    {
        string? value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (value == null)
        {
            return null;
        }

        return int.Parse(value);
    }

    public static UserRole? GetRoleOrNull(this ClaimsPrincipal user)
    {
        string? value = user.FindFirstValue(ClaimTypes.Role);
        if (value == null)
        {
            return null;
        }

        bool isParsed = Enum.TryParse(value, out UserRole role);
        if (!isParsed)
        {
            return null;
        }

        return role;
    }
}
