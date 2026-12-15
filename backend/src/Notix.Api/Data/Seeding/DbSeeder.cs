using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Notix.Api.Configuration;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;

namespace Notix.Api.Data.Seeding;

public class DbSeeder(NotixDbContext db, IOptions<AdminOptions> adminOptions, ILogger<DbSeeder> logger)
{
    public const string AdminDisplayName = "Administrator";

    public async Task SeedAsync()
    {
        await SeedAdminAsync();
    }

    private async Task SeedAdminAsync()
    {
        if (await db.Users.AnyAsync(u => u.Role == UserRole.Admin))
            return;

        var options = adminOptions.Value;
        if (string.IsNullOrWhiteSpace(options.Email) || string.IsNullOrWhiteSpace(options.Password))
        {
            logger.LogWarning("Admin:Email or Admin:Password is not set; the admin account was not created.");
            return;
        }

        var email = options.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email))
        {
            logger.LogWarning("A non-admin user already uses {AdminEmail}; the admin account was not created.", email);
            return;
        }

        var admin = new User
        {
            Email = email,
            DisplayName = AdminDisplayName,
            Role = UserRole.Admin
        };
        admin.PasswordHash = new PasswordHasher<User>().HashPassword(admin, options.Password);

        db.Users.Add(admin);
        await db.SaveChangesAsync();

        logger.LogInformation("Admin account {AdminEmail} created.", email);
    }
}
