using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notix.Api.Logging;
using Notix.Api.Models.Dtos.Admin;
using Notix.Api.Security.Authorization;

namespace Notix.Api.Controllers;

[ApiController]
[Route("api/admin/logs")]
[Authorize(Policy = Policies.AdminOnly)]
public class AdminLogsController : ControllerBase
{
    private readonly IActivityLogReader activityLogReader;

    public AdminLogsController(IActivityLogReader activityLogReader)
    {
        this.activityLogReader = activityLogReader;
    }

    [HttpGet]
    public async Task<IActionResult> GetLogs([FromQuery] string? date, [FromQuery] int? userId, [FromQuery] string? action)
    {
        List<ActivityLogEntryResponse> entries = await activityLogReader.ReadAsync(date, userId, action);
        return Ok(entries);
    }

    [HttpGet("download")]
    public IActionResult Download([FromQuery] string? date)
    {
        LogFileDownload download = activityLogReader.OpenForDownload(date);
        return File(download.Content, "text/plain", download.FileName);
    }
}
