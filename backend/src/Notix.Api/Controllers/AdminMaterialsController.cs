using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notix.Api.Models.Dtos.Admin;
using Notix.Api.Security.Authorization;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Controllers;

[ApiController]
[Route("api/admin/materials")]
[Authorize(Policy = Policies.AdminOnly)]
public class AdminMaterialsController : ControllerBase
{
    private readonly IAdminMaterialService adminMaterialService;

    public AdminMaterialsController(IAdminMaterialService adminMaterialService)
    {
        this.adminMaterialService = adminMaterialService;
    }

    [HttpGet]
    public async Task<IActionResult> GetMaterials([FromQuery] string? status)
    {
        List<AdminMaterialListItem> materials = await adminMaterialService.GetMaterialsAsync(status);
        return Ok(materials);
    }

    [HttpPost("{id:int}/approve")]
    public async Task<IActionResult> Approve(int id)
    {
        await adminMaterialService.ApproveAsync(id, HttpContext.User.GetUserId(), GetEmail());
        return NoContent();
    }

    [HttpPost("{id:int}/reject")]
    public async Task<IActionResult> Reject(int id, RejectMaterialRequest request)
    {
        await adminMaterialService.RejectAsync(id, HttpContext.User.GetUserId(), GetEmail(), request);
        return NoContent();
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, AdminMaterialUpdateRequest request)
    {
        await adminMaterialService.UpdateAsync(id, HttpContext.User.GetUserId(), GetEmail(), request);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await adminMaterialService.DeleteAsync(id, HttpContext.User.GetUserId(), GetEmail());
        return NoContent();
    }

    private string? GetEmail()
    {
        return HttpContext.User.FindFirstValue(ClaimTypes.Email);
    }
}
