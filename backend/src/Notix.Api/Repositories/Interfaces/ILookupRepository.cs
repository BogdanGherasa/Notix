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
}
