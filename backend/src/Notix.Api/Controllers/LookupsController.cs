using Microsoft.AspNetCore.Mvc;
using Notix.Api.Models.Dtos.Lookups;
using Notix.Api.Repositories.Common;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Controllers;

[ApiController]
public class LookupsController : ControllerBase
{
    private readonly ILookupService lookupService;

    public LookupsController(ILookupService lookupService)
    {
        this.lookupService = lookupService;
    }

    [HttpGet("api/lookups/categories")]
    public async Task<IActionResult> GetCategories()
    {
        List<CategoryResponse> categories = await lookupService.GetCategoriesAsync();
        return Ok(categories);
    }

    [HttpGet("api/lookups/universities")]
    public async Task<IActionResult> GetUniversities()
    {
        List<UniversityResponse> universities = await lookupService.GetUniversitiesAsync();
        return Ok(universities);
    }

    [HttpGet("api/stats")]
    public async Task<IActionResult> GetStats()
    {
        SiteStats stats = await lookupService.GetStatsAsync();
        return Ok(stats);
    }
}
