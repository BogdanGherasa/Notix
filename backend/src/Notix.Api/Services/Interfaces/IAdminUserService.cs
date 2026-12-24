using Notix.Api.Models.Dtos.Admin;

namespace Notix.Api.Services.Interfaces;

public interface IAdminUserService
{
    Task<List<AdminUserResponse>> GetUsersAsync();

    Task BlockAsync(int userId, int adminId, string? adminEmail);

    Task UnblockAsync(int userId, int adminId, string? adminEmail);
}
