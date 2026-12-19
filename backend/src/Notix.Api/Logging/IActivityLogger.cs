using Notix.Api.Models.Enums;

namespace Notix.Api.Logging;

public interface IActivityLogger
{
    void Log(ActivityAction action, int? userId, string? email, string? details = null);
}
