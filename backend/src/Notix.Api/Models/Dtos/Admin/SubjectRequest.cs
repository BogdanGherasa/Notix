namespace Notix.Api.Models.Dtos.Admin;

public sealed class SubjectRequest
{
    public int FacultyId { get; init; }
    public string Name { get; init; } = string.Empty;
    public int StudyYear { get; init; }
}
