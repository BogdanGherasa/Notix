using Notix.Api.Models.Entities;

namespace Notix.Api.Models.Dtos.Lookups;

public sealed record SubjectResponse(int Id, string Name, int StudyYear)
{
    public static SubjectResponse FromSubject(Subject subject)
    {
        return new SubjectResponse(
            Id: subject.Id,
            Name: subject.Name,
            StudyYear: subject.StudyYear);
    }
}

public sealed record FacultyResponse(int Id, string Name, List<SubjectResponse> Subjects)
{
    public static FacultyResponse FromFaculty(Faculty faculty)
    {
        List<SubjectResponse> subjects = new List<SubjectResponse>();
        foreach (Subject subject in faculty.Subjects)
        {
            subjects.Add(SubjectResponse.FromSubject(subject));
        }

        return new FacultyResponse(
            Id: faculty.Id,
            Name: faculty.Name,
            Subjects: subjects);
    }
}

public sealed record UniversityResponse(int Id, string Name, string City, List<FacultyResponse> Faculties)
{
    public static UniversityResponse FromUniversity(University university)
    {
        List<FacultyResponse> faculties = new List<FacultyResponse>();
        foreach (Faculty faculty in university.Faculties)
        {
            faculties.Add(FacultyResponse.FromFaculty(faculty));
        }

        return new UniversityResponse(
            Id: university.Id,
            Name: university.Name,
            City: university.City,
            Faculties: faculties);
    }
}
