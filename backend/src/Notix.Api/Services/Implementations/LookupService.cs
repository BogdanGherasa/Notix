using Notix.Api.Models.Dtos.Lookups;
using Notix.Api.Models.Entities;
using Notix.Api.Repositories.Common;
using Notix.Api.Repositories.Interfaces;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Services.Implementations;

public class LookupService : ILookupService
{
    private readonly ILookupRepository lookupRepository;

    public LookupService(ILookupRepository lookupRepository)
    {
        this.lookupRepository = lookupRepository;
    }

    public async Task<List<CategoryResponse>> GetCategoriesAsync()
    {
        List<Category> categories = await lookupRepository.GetCategoriesAsync();
        return categories.Select(CategoryResponse.FromCategory).ToList();
    }

    public async Task<List<UniversityResponse>> GetUniversitiesAsync()
    {
        List<University> universities = await lookupRepository.GetUniversitiesWithFacultiesAndSubjectsAsync();
        return universities.Select(UniversityResponse.FromUniversity).ToList();
    }

    public Task<SiteStats> GetStatsAsync()
    {
        return lookupRepository.GetSiteStatsAsync();
    }
}
