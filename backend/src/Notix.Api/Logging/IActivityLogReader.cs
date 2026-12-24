using Notix.Api.Models.Dtos.Admin;

namespace Notix.Api.Logging;

public interface IActivityLogReader
{
    Task<List<ActivityLogEntryResponse>> ReadAsync(string? date, int? userId, string? action);

    LogFileDownload OpenForDownload(string? date);
}
