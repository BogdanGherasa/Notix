using Notix.Api.Models.Entities;

namespace Notix.Api.Models.Dtos.Admin;

public sealed record AdminSubjectResponse(
    int Id,
    int FacultyId,
    string FacultyName,
    string UniversityName,
    string Name,
    int StudyYear)
{
    public static AdminSubjectResponse FromSubject(Subject subject, Faculty faculty)
    {
        return new AdminSubjectResponse(
            Id: subject.Id,
            FacultyId: faculty.Id,
            FacultyName: faculty.Name,
            UniversityName: faculty.University.Name,
            Name: subject.Name,
            StudyYear: subject.StudyYear);
    }
}
