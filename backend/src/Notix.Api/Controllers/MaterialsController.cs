using Microsoft.AspNetCore.Mvc;
using Notix.Api.Models.Dtos.Catalog;
using Notix.Api.Repositories.Common;
using Notix.Api.Security.Authorization;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Controllers;

[ApiController]
[Route("api/materials")]
public class MaterialsController : ControllerBase
{
    private readonly ICatalogService catalogService;

    public MaterialsController(ICatalogService catalogService)
    {
        this.catalogService = catalogService;
    }

    [HttpGet]
    public async Task<IActionResult> GetCatalog([FromQuery] CatalogQueryRequest request)
    {
        PagedResult<MaterialCardResponse> result = await catalogService.GetCatalogAsync(request);
        return Ok(result);
    }

    [HttpGet("featured")]
    public async Task<IActionResult> GetFeatured()
    {
        List<MaterialCardResponse> materials = await catalogService.GetFeaturedAsync();
        return Ok(materials);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetDetails(int id)
    {
        MaterialDetailsResponse details = await catalogService.GetDetailsAsync(
            id, HttpContext.User.GetUserIdOrNull(), HttpContext.User.GetRoleOrNull());
        return Ok(details);
    }

    [HttpGet("{id:int}/similar")]
    public async Task<IActionResult> GetSimilar(int id)
    {
        List<MaterialCardResponse> materials = await catalogService.GetSimilarAsync(
            id, HttpContext.User.GetUserIdOrNull(), HttpContext.User.GetRoleOrNull());
        return Ok(materials);
    }

    [HttpGet("{id:int}/reviews")]
    public async Task<IActionResult> GetReviews(int id)
    {
        List<ReviewResponse> reviews = await catalogService.GetReviewsAsync(
            id, HttpContext.User.GetUserIdOrNull(), HttpContext.User.GetRoleOrNull());
        return Ok(reviews);
    }
}
