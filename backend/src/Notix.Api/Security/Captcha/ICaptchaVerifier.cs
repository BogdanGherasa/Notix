namespace Notix.Api.Security.Captcha;

public interface ICaptchaVerifier
{
    Task<bool> VerifyAsync(string? token);
}
