using Notix.Api.Models.Dtos.Lookups;
using Notix.Api.Repositories.Common;

namespace Notix.Api.Services.Interfaces;

public interface ILookupService
{
    Task<List<CategoryResponse>> GetCategoriesAsync();

    Task<List<UniversityResponse>> GetUniversitiesAsync();

    Task<SiteStats> GetStatsAsync();
}
