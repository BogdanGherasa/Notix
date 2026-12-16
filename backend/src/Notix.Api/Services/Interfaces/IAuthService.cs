using Notix.Api.Models.Dtos.Auth;
using Notix.Api.Models.Entities;

namespace Notix.Api.Services.Interfaces;

public interface IAuthService
{
    Task<User> RegisterAsync(RegisterRequest request);

    Task<User> LoginAsync(LoginRequest request);

    Task<User> GetUserAsync(int userId);
}
