namespace Notix.Api.Models.Dtos.Auth;

public sealed class LoginRequest
{
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string? CaptchaToken { get; init; }
}
