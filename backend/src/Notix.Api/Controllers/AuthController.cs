using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notix.Api.Models.Dtos.Auth;
using Notix.Api.Logging;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Security.Authorization;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    public const string CsrfCookieName = "XSRF-TOKEN";

    private readonly IAuthService authService;
    private readonly IAntiforgery antiforgery;
    private readonly IActivityLogger activityLogger;

    public AuthController(IAuthService authService, IAntiforgery antiforgery, IActivityLogger activityLogger)
    {
        this.authService = authService;
        this.antiforgery = antiforgery;
        this.activityLogger = activityLogger;
    }

    [HttpGet("csrf")]
    public IActionResult GetCsrfToken()
    {
        IssueCsrfToken();
        return NoContent();
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        User user = await authService.RegisterAsync(request);
        await SignInAsync(user);
        return Ok(CurrentUserResponse.FromUser(user));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        User user = await authService.LoginAsync(request);
        await SignInAsync(user);
        return Ok(CurrentUserResponse.FromUser(user));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        if (HttpContext.User.Identity?.IsAuthenticated == true)
        {
            int userId = HttpContext.User.GetUserId();
            string? email = HttpContext.User.FindFirstValue(ClaimTypes.Email);
            activityLogger.Log(ActivityAction.Logout, userId, email);
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());
        IssueCsrfToken();
        return NoContent();
    }

    [AllowAnonymous]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        if (HttpContext.User.Identity?.IsAuthenticated != true)
        {
            return NoContent();
        }

        int userId = HttpContext.User.GetUserId();
        User user = await authService.GetUserAsync(userId);
        return Ok(CurrentUserResponse.FromUser(user));
    }

    private async Task SignInAsync(User user)
    {
        List<Claim> claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };

        ClaimsIdentity identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        ClaimsPrincipal principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        HttpContext.User = principal;
        IssueCsrfToken();
    }

    private void IssueCsrfToken()
    {
        AntiforgeryTokenSet tokens = antiforgery.GetAndStoreTokens(HttpContext);

        CookieOptions options = new CookieOptions
        {
            HttpOnly = false,
            SameSite = SameSiteMode.Strict,
            Secure = Request.IsHttps,
            Path = "/"
        };

        Response.Cookies.Append(CsrfCookieName, tokens.RequestToken!, options);
    }
}
