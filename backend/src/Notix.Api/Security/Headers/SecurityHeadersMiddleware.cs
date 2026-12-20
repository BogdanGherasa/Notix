namespace Notix.Api.Security.Headers;

public class SecurityHeadersMiddleware
{
    private const string ContentSecurityPolicy =
        "default-src 'self'; " +
        "script-src 'self' https://www.google.com/recaptcha/ https://www.gstatic.com/recaptcha/; " +
        "frame-src https://www.google.com/recaptcha/ https://recaptcha.google.com/recaptcha/; " +
        "style-src 'self' 'unsafe-inline'; " +
        "img-src 'self' data:; " +
        "font-src 'self'; " +
        "connect-src 'self'; " +
        "object-src 'none'; " +
        "base-uri 'self'; " +
        "form-action 'self'; " +
        "frame-ancestors 'none'";

    private readonly RequestDelegate next;
    private readonly bool isProduction;

    public SecurityHeadersMiddleware(RequestDelegate next, IHostEnvironment environment)
    {
        this.next = next;
        this.isProduction = environment.IsProduction();
    }

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(AddSecurityHeadersAsync, context);

        await next(context);
    }

    private Task AddSecurityHeadersAsync(object state)
    {
        HttpContext context = (HttpContext)state;
        AddSecurityHeaders(context);
        return Task.CompletedTask;
    }

    private void AddSecurityHeaders(HttpContext context)
    {
        IHeaderDictionary headers = context.Response.Headers;

        if (isProduction)
        {
            headers["Content-Security-Policy"] = ContentSecurityPolicy + "; upgrade-insecure-requests";
        }
        else
        {
            headers["Content-Security-Policy"] = ContentSecurityPolicy;
        }

        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";

        if (isProduction && context.Request.IsHttps)
        {
            headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
        }
    }
}
