using Notix.Api.Models.Entities;
using Notix.Api.Repositories.Common;

namespace Notix.Api.Repositories.Interfaces;

public interface ILookupRepository
{
    Task<List<Category>> GetCategoriesAsync();
    Task<List<University>> GetUniversitiesWithFacultiesAndSubjectsAsync();
    Task<Subject?> GetSubjectAsync(int subjectId);
    Task<bool> CategoryExistsAsync(int categoryId);
    Task<SiteStats> GetSiteStatsAsync();
    Task<List<University>> GetUniversitiesAsync();
    Task<List<Faculty>> GetFacultiesAsync();
    Task<List<Subject>> GetSubjectsAsync();
    Task<Faculty?> GetFacultyAsync(int facultyId);
    Task<bool> CategoryHasMaterialsAsync(int categoryId);
    Task<bool> UniversityHasFacultiesAsync(int universityId);
    Task<bool> FacultyHasSubjectsAsync(int facultyId);
    Task<bool> SubjectHasMaterialsAsync(int subjectId);
}
