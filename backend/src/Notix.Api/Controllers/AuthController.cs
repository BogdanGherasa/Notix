using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notix.Api.Models.Dtos.Auth;
using Notix.Api.Models.Entities;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    public const string CsrfCookieName = "XSRF-TOKEN";

    private readonly IAuthService authService;
    private readonly IAntiforgery antiforgery;

    public AuthController(IAuthService authService, IAntiforgery antiforgery)
    {
        this.authService = authService;
        this.antiforgery = antiforgery;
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
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());
        IssueCsrfToken();
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        int userId = GetCurrentUserId();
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

    private int GetCurrentUserId()
    {
        string? value = HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.Parse(value!);
    }
}
