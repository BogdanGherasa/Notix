using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notix.Api.Models.Dtos.Admin;
using Notix.Api.Security.Authorization;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Controllers;

[ApiController]
[Route("api/admin/users")]
[Authorize(Policy = Policies.AdminOnly)]
public class AdminUsersController : ControllerBase
{
    private readonly IAdminUserService adminUserService;

    public AdminUsersController(IAdminUserService adminUserService)
    {
        this.adminUserService = adminUserService;
    }

    [HttpGet]
    public async Task<IActionResult> GetUsers()
    {
        List<AdminUserResponse> users = await adminUserService.GetUsersAsync();
        return Ok(users);
    }

    [HttpPost("{id:int}/block")]
    public async Task<IActionResult> Block(int id)
    {
        await adminUserService.BlockAsync(id, HttpContext.User.GetUserId(), GetEmail());
        return NoContent();
    }

    [HttpPost("{id:int}/unblock")]
    public async Task<IActionResult> Unblock(int id)
    {
        await adminUserService.UnblockAsync(id, HttpContext.User.GetUserId(), GetEmail());
        return NoContent();
    }

    private string? GetEmail()
    {
        return HttpContext.User.FindFirstValue(ClaimTypes.Email);
    }
}
