namespace Notix.Api.Models.Dtos.Admin;

public sealed class FacultyRequest
{
    public int UniversityId { get; init; }
    public string Name { get; init; } = string.Empty;
}
