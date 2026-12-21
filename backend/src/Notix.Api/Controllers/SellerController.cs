using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notix.Api.Models.Dtos.Seller;
using Notix.Api.Security.Authorization;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Controllers;

[ApiController]
[Route("api/seller/materials")]
[Authorize(Policy = Policies.SellerOnly)]
public class SellerController : ControllerBase
{
    private const long MaxUploadBytes = 80 * 1024 * 1024;

    private readonly IMaterialService materialService;

    public SellerController(IMaterialService materialService)
    {
        this.materialService = materialService;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyMaterials()
    {
        int sellerId = HttpContext.User.GetUserId();
        List<SellerMaterialListItem> materials = await materialService.GetMyMaterialsAsync(sellerId);
        return Ok(materials);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetMyMaterial(int id)
    {
        int sellerId = HttpContext.User.GetUserId();
        SellerMaterialResponse material = await materialService.GetMyMaterialAsync(sellerId, id);
        return Ok(material);
    }

    [HttpPost]
    [RequestSizeLimit(MaxUploadBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
    public async Task<IActionResult> Create([FromForm] MaterialFormRequest request)
    {
        int sellerId = HttpContext.User.GetUserId();
        string? sellerEmail = HttpContext.User.FindFirstValue(ClaimTypes.Email);

        SellerMaterialResponse material = await materialService.CreateAsync(sellerId, sellerEmail, request);
        return Created("/api/seller/materials/" + material.Id, material);
    }

    [HttpPut("{id:int}")]
    [RequestSizeLimit(MaxUploadBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
    public async Task<IActionResult> Update(int id, [FromForm] MaterialFormRequest request)
    {
        int sellerId = HttpContext.User.GetUserId();
        string? sellerEmail = HttpContext.User.FindFirstValue(ClaimTypes.Email);

        SellerMaterialResponse material = await materialService.UpdateAsync(sellerId, sellerEmail, id, request);
        return Ok(material);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        int sellerId = HttpContext.User.GetUserId();
        string? sellerEmail = HttpContext.User.FindFirstValue(ClaimTypes.Email);

        await materialService.DeleteAsync(sellerId, sellerEmail, id);
        return NoContent();
    }
}
