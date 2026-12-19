using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Notix.Api.Configuration;

namespace Notix.Api.Controllers;

[ApiController]
[Route("api/config")]
public class ConfigController : ControllerBase
{
    private readonly RecaptchaOptions recaptchaOptions;

    public ConfigController(IOptions<RecaptchaOptions> recaptchaOptions)
    {
        this.recaptchaOptions = recaptchaOptions.Value;
    }

    [HttpGet("public")]
    public IActionResult GetPublicConfig()
    {
        return Ok(new { recaptchaSiteKey = recaptchaOptions.SiteKey });
    }
}
