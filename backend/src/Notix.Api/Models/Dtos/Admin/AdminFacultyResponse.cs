using Notix.Api.Models.Entities;

namespace Notix.Api.Models.Dtos.Admin;

public sealed record AdminFacultyResponse(int Id, int UniversityId, string UniversityName, string Name)
{
    public static AdminFacultyResponse FromFaculty(Faculty faculty, University university)
    {
        return new AdminFacultyResponse(
            Id: faculty.Id,
            UniversityId: university.Id,
            UniversityName: university.Name,
            Name: faculty.Name);
    }
}
