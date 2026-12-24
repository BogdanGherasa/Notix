namespace Notix.Api.Models.Dtos.Admin;

public sealed record ActivityLogEntryResponse(
    string Time,
    string Action,
    int? UserId,
    string? Email,
    string? Ip,
    string? Details);
