using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;

namespace Notix.Api.Security.RateLimiting;

public static class RateLimitingServiceCollectionExtensions
{
    public static IServiceCollection AddNotixRateLimiting(this IServiceCollection services)
    {
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownProxies.Add(IPAddress.Loopback);
            options.KnownProxies.Add(IPAddress.IPv6Loopback);
        });

        services.AddRateLimiter(options =>
        {
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                if (!context.Request.Path.StartsWithSegments("/api"))
                {
                    return RateLimitPartition.GetNoLimiter("not-api");
                }

                string ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                return RateLimitPartition.GetFixedWindowLimiter(ip, key => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 100,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                });
            });

            options.OnRejected = async (context, cancellationToken) =>
            {
                HttpContext httpContext = context.HttpContext;

                ILogger logger = httpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("Notix.RateLimiting");
                logger.LogWarning("Rate limit exceeded for {Ip} on {Path}.",
                    httpContext.Connection.RemoteIpAddress, httpContext.Request.Path);

                httpContext.Response.StatusCode = 429;
                httpContext.Response.Headers.RetryAfter = "60";
                await httpContext.Response.WriteAsJsonAsync(
                    new { error = "Too many requests. Try again in a minute." }, cancellationToken);
            };
        });

        return services;
    }
}
