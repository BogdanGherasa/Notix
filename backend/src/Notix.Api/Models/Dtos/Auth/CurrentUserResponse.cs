using Notix.Api.Models.Entities;

namespace Notix.Api.Models.Dtos.Auth;

public sealed record CurrentUserResponse(int Id, string Email, string DisplayName, string Role)
{
    public static CurrentUserResponse FromUser(User user)
    {
        return new CurrentUserResponse(
            Id: user.Id,
            Email: user.Email,
            DisplayName: user.DisplayName,
            Role: user.Role.ToString());
    }
}
