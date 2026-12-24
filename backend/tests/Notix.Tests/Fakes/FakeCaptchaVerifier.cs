using Notix.Api.Security.Captcha;

namespace Notix.Tests.Fakes;

public class FakeCaptchaVerifier : ICaptchaVerifier
{
    public bool Result { get; set; } = true;

    public Task<bool> VerifyAsync(string? token)
    {
        return Task.FromResult(Result);
    }
}
