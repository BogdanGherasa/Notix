using Notix.Api.Exceptions.Common;
using Notix.Api.Logging;
using Notix.Api.Models.Dtos.Admin;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Interfaces;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Services.Implementations;

public class AdminUserService : IAdminUserService
{
    private readonly IUserRepository userRepository;
    private readonly IActivityLogger activityLogger;

    public AdminUserService(IUserRepository userRepository, IActivityLogger activityLogger)
    {
        this.userRepository = userRepository;
        this.activityLogger = activityLogger;
    }

    public async Task<List<AdminUserResponse>> GetUsersAsync()
    {
        List<User> users = await userRepository.GetAllOrderedAsync();
        return users.Select(AdminUserResponse.FromUser).ToList();
    }

    public async Task BlockAsync(int userId, int adminId, string? adminEmail)
    {
        User user = await GetUserAsync(userId);
        if (user.Role == UserRole.Admin)
        {
            throw new ValidationException("Administrator accounts cannot be blocked.");
        }

        user.IsBlocked = true;
        await userRepository.SaveChangesAsync();

        activityLogger.Log(ActivityAction.UserBlocked, adminId, adminEmail, "User " + user.Id);
    }

    public async Task UnblockAsync(int userId, int adminId, string? adminEmail)
    {
        User user = await GetUserAsync(userId);

        user.IsBlocked = false;
        await userRepository.SaveChangesAsync();

        activityLogger.Log(ActivityAction.UserUnblocked, adminId, adminEmail, "User " + user.Id);
    }

    private async Task<User> GetUserAsync(int userId)
    {
        User? user = await userRepository.GetByIdAsync(userId);
        if (user == null)
        {
            throw new NotFoundException("User not found.");
        }

        return user;
    }
}
