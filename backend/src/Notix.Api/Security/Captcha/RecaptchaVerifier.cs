using Microsoft.Extensions.Options;
using Notix.Api.Configuration;

namespace Notix.Api.Security.Captcha;

public class RecaptchaVerifier : ICaptchaVerifier
{
    private const string VerifyUrl = "https://www.google.com/recaptcha/api/siteverify";

    private readonly HttpClient httpClient;
    private readonly RecaptchaOptions options;
    private readonly ILogger<RecaptchaVerifier> logger;

    public RecaptchaVerifier(HttpClient httpClient, IOptions<RecaptchaOptions> options, ILogger<RecaptchaVerifier> logger)
    {
        this.httpClient = httpClient;
        this.options = options.Value;
        this.logger = logger;
    }

    public async Task<bool> VerifyAsync(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(options.SecretKey))
        {
            logger.LogWarning("Recaptcha:SecretKey is not set; CAPTCHA verification fails.");
            return false;
        }

        Dictionary<string, string> form = new Dictionary<string, string>
        {
            ["secret"] = options.SecretKey,
            ["response"] = token
        };

        try
        {
            HttpResponseMessage response = await httpClient.PostAsync(VerifyUrl, new FormUrlEncodedContent(form));
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("reCAPTCHA returned HTTP {StatusCode}.", (int)response.StatusCode);
                return false;
            }

            RecaptchaResponse? result = await response.Content.ReadFromJsonAsync<RecaptchaResponse>();
            return result != null && result.Success;
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Could not reach the reCAPTCHA service.");
            return false;
        }
        catch (TaskCanceledException)
        {
            logger.LogWarning("The reCAPTCHA service did not respond in time.");
            return false;
        }
    }

    private sealed class RecaptchaResponse
    {
        public bool Success { get; set; }
    }
}
