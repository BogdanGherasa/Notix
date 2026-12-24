using Microsoft.AspNetCore.Identity;
using Notix.Api.Exceptions.Common;
using Notix.Api.Models.Dtos.Auth;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Implementations;
using Notix.Api.Services.Implementations;
using Notix.Tests.Fakes;
using Notix.Tests.Helpers;

namespace Notix.Tests;

public class AuthServiceTests : IDisposable
{
    private readonly TestDatabase database = new TestDatabase();
    private readonly FakeActivityLogger activityLogger = new FakeActivityLogger();
    private readonly AuthService service;

    public AuthServiceTests()
    {
        service = new AuthService(new UserRepository(database.Context), activityLogger, new FakeCaptchaVerifier());
    }

    [Fact]
    public async Task AuthService_RejectsBlockedUser()
    {
        User user = database.AddUser("buyer@test.ro", UserRole.Buyer);
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, "Buyer1234");
        user.IsBlocked = true;
        database.Context.SaveChanges();

        LoginRequest request = new LoginRequest { Email = "buyer@test.ro", Password = "Buyer1234", CaptchaToken = "ok" };

        await Assert.ThrowsAsync<ForbiddenException>(() => service.LoginAsync(request));

        Assert.Equal(1, activityLogger.Count(ActivityAction.LoginFailed));
        Assert.Equal(0, activityLogger.Count(ActivityAction.Login));
    }

    public void Dispose()
    {
        database.Dispose();
    }
}
