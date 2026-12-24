using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Notix.Api.Configuration;
using Notix.Api.Exceptions.Common;
using Notix.Api.Models.Dtos.Admin;

namespace Notix.Api.Logging;

public class ActivityLogReader : IActivityLogReader
{
    private const string DateFormat = "yyyy-MM-dd";

    private readonly string logsRoot;

    public ActivityLogReader(IOptions<LogsOptions> logsOptions)
    {
        this.logsRoot = logsOptions.Value.Root;
    }

    public async Task<List<ActivityLogEntryResponse>> ReadAsync(string? date, int? userId, string? action)
    {
        DateOnly day = ParseDate(date);
        string path = GetLogFilePath(day);

        List<ActivityLogEntryResponse> entries = new List<ActivityLogEntryResponse>();
        if (!File.Exists(path))
        {
            return entries;
        }

        using (FileStream stream = OpenShared(path))
        using (StreamReader reader = new StreamReader(stream))
        {
            string? line = await reader.ReadLineAsync();
            while (line != null)
            {
                ActivityLogEntryResponse? entry = ParseLine(line);
                if (entry != null && Matches(entry, userId, action))
                {
                    entries.Add(entry);
                }

                line = await reader.ReadLineAsync();
            }
        }

        entries.Reverse();
        return entries;
    }

    public LogFileDownload OpenForDownload(string? date)
    {
        DateOnly day = ParseDate(date);
        string path = GetLogFilePath(day);

        if (!File.Exists(path))
        {
            throw new NotFoundException("There is no activity log for this day.");
        }

        string fileName = "activity-" + day.ToString(DateFormat, CultureInfo.InvariantCulture) + ".log";
        return new LogFileDownload(OpenShared(path), fileName);
    }

    private static DateOnly ParseDate(string? date)
    {
        if (string.IsNullOrWhiteSpace(date))
        {
            return DateOnly.FromDateTime(DateTime.Now);
        }

        bool isValid = DateOnly.TryParseExact(date, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly day);
        if (!isValid)
        {
            throw new ValidationException("The date must have the format yyyy-MM-dd.");
        }

        return day;
    }

    private string GetLogFilePath(DateOnly day)
    {
        string fileName = "activity-" + day.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".log";
        return Path.Combine(logsRoot, fileName);
    }

    private static FileStream OpenShared(string path)
    {
        return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
    }

    private static ActivityLogEntryResponse? ParseLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return null;
        }

        try
        {
            using (JsonDocument document = JsonDocument.Parse(line))
            {
                JsonElement root = document.RootElement;

                return new ActivityLogEntryResponse(
                    Time: ReadString(root, "@t") ?? string.Empty,
                    Action: ReadString(root, "Action") ?? string.Empty,
                    UserId: ReadInt(root, "UserId"),
                    Email: ReadString(root, "Email"),
                    Ip: ReadString(root, "Ip"),
                    Details: ReadString(root, "Details"));
            }
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? ReadString(JsonElement root, string name)
    {
        bool found = root.TryGetProperty(name, out JsonElement value);
        if (found && value.ValueKind == JsonValueKind.String)
        {
            return value.GetString();
        }

        return null;
    }

    private static int? ReadInt(JsonElement root, string name)
    {
        bool found = root.TryGetProperty(name, out JsonElement value);
        if (found && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number))
        {
            return number;
        }

        return null;
    }

    private static bool Matches(ActivityLogEntryResponse entry, int? userId, string? action)
    {
        if (userId != null && entry.UserId != userId)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(action) && !string.Equals(entry.Action, action.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return true;
    }
}
