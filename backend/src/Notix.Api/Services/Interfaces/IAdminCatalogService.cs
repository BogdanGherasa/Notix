using Notix.Api.Models.Dtos.Admin;
using Notix.Api.Models.Dtos.Lookups;

namespace Notix.Api.Services.Interfaces;

public interface IAdminCatalogService
{
    Task<List<CategoryResponse>> GetCategoriesAsync();
    Task<CategoryResponse> CreateCategoryAsync(CategoryRequest request, int adminId, string? adminEmail);
    Task<CategoryResponse> UpdateCategoryAsync(int categoryId, CategoryRequest request, int adminId, string? adminEmail);
    Task DeleteCategoryAsync(int categoryId, int adminId, string? adminEmail);

    Task<List<AdminUniversityResponse>> GetUniversitiesAsync();
    Task<AdminUniversityResponse> CreateUniversityAsync(UniversityRequest request, int adminId, string? adminEmail);
    Task<AdminUniversityResponse> UpdateUniversityAsync(int universityId, UniversityRequest request, int adminId, string? adminEmail);
    Task DeleteUniversityAsync(int universityId, int adminId, string? adminEmail);

    Task<List<AdminFacultyResponse>> GetFacultiesAsync();
    Task<AdminFacultyResponse> CreateFacultyAsync(FacultyRequest request, int adminId, string? adminEmail);
    Task<AdminFacultyResponse> UpdateFacultyAsync(int facultyId, FacultyRequest request, int adminId, string? adminEmail);
    Task DeleteFacultyAsync(int facultyId, int adminId, string? adminEmail);

    Task<List<AdminSubjectResponse>> GetSubjectsAsync();
    Task<AdminSubjectResponse> CreateSubjectAsync(SubjectRequest request, int adminId, string? adminEmail);
    Task<AdminSubjectResponse> UpdateSubjectAsync(int subjectId, SubjectRequest request, int adminId, string? adminEmail);
    Task DeleteSubjectAsync(int subjectId, int adminId, string? adminEmail);
}
