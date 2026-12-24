using Notix.Api.Models.Entities;

namespace Notix.Api.Models.Dtos.Admin;

public sealed record AdminUserResponse(
    int Id,
    string Email,
    string DisplayName,
    string Role,
    bool IsBlocked,
    DateTime CreatedAt)
{
    public static AdminUserResponse FromUser(User user)
    {
        return new AdminUserResponse(
            Id: user.Id,
            Email: user.Email,
            DisplayName: user.DisplayName,
            Role: user.Role.ToString(),
            IsBlocked: user.IsBlocked,
            CreatedAt: user.CreatedAt);
    }
}
