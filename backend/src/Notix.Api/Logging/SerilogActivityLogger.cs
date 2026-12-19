using Microsoft.Extensions.Options;
using Notix.Api.Configuration;
using Notix.Api.Models.Enums;
using Serilog;
using Serilog.Formatting.Compact;

namespace Notix.Api.Logging;

public class SerilogActivityLogger : IActivityLogger, IDisposable
{
    private readonly Serilog.Core.Logger logger;
    private readonly IHttpContextAccessor httpContextAccessor;

    public SerilogActivityLogger(IOptions<LogsOptions> logsOptions, IHttpContextAccessor httpContextAccessor)
    {
        this.httpContextAccessor = httpContextAccessor;

        string path = Path.Combine(logsOptions.Value.Root, "activity-.log");

        this.logger = new LoggerConfiguration()
            .WriteTo.File(
                new CompactJsonFormatter(),
                path,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30)
            .CreateLogger();
    }

    public void Log(ActivityAction action, int? userId, string? email, string? details = null)
    {
        string? ip = httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

        logger.Information(
            "{Action} user={UserId} email={Email} ip={Ip} details={Details}",
            action.ToString(), userId, email, ip, details);
    }

    public void Dispose()
    {
        logger.Dispose();
    }
}
