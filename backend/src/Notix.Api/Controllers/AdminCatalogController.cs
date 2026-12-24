using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notix.Api.Models.Dtos.Admin;
using Notix.Api.Models.Dtos.Lookups;
using Notix.Api.Security.Authorization;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Policy = Policies.AdminOnly)]
public class AdminCatalogController : ControllerBase
{
    private readonly IAdminCatalogService adminCatalogService;

    public AdminCatalogController(IAdminCatalogService adminCatalogService)
    {
        this.adminCatalogService = adminCatalogService;
    }

    // ===== Categories =====

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories()
    {
        List<CategoryResponse> categories = await adminCatalogService.GetCategoriesAsync();
        return Ok(categories);
    }

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory(CategoryRequest request)
    {
        CategoryResponse category = await adminCatalogService.CreateCategoryAsync(request, HttpContext.User.GetUserId(), GetEmail());
        return Created("/api/admin/categories/" + category.Id, category);
    }

    [HttpPut("categories/{id:int}")]
    public async Task<IActionResult> UpdateCategory(int id, CategoryRequest request)
    {
        CategoryResponse category = await adminCatalogService.UpdateCategoryAsync(id, request, HttpContext.User.GetUserId(), GetEmail());
        return Ok(category);
    }

    [HttpDelete("categories/{id:int}")]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        await adminCatalogService.DeleteCategoryAsync(id, HttpContext.User.GetUserId(), GetEmail());
        return NoContent();
    }

    // ===== Universities =====

    [HttpGet("universities")]
    public async Task<IActionResult> GetUniversities()
    {
        List<AdminUniversityResponse> universities = await adminCatalogService.GetUniversitiesAsync();
        return Ok(universities);
    }

    [HttpPost("universities")]
    public async Task<IActionResult> CreateUniversity(UniversityRequest request)
    {
        AdminUniversityResponse university = await adminCatalogService.CreateUniversityAsync(request, HttpContext.User.GetUserId(), GetEmail());
        return Created("/api/admin/universities/" + university.Id, university);
    }

    [HttpPut("universities/{id:int}")]
    public async Task<IActionResult> UpdateUniversity(int id, UniversityRequest request)
    {
        AdminUniversityResponse university = await adminCatalogService.UpdateUniversityAsync(id, request, HttpContext.User.GetUserId(), GetEmail());
        return Ok(university);
    }

    [HttpDelete("universities/{id:int}")]
    public async Task<IActionResult> DeleteUniversity(int id)
    {
        await adminCatalogService.DeleteUniversityAsync(id, HttpContext.User.GetUserId(), GetEmail());
        return NoContent();
    }

    // ===== Faculties =====

    [HttpGet("faculties")]
    public async Task<IActionResult> GetFaculties()
    {
        List<AdminFacultyResponse> faculties = await adminCatalogService.GetFacultiesAsync();
        return Ok(faculties);
    }

    [HttpPost("faculties")]
    public async Task<IActionResult> CreateFaculty(FacultyRequest request)
    {
        AdminFacultyResponse faculty = await adminCatalogService.CreateFacultyAsync(request, HttpContext.User.GetUserId(), GetEmail());
        return Created("/api/admin/faculties/" + faculty.Id, faculty);
    }

    [HttpPut("faculties/{id:int}")]
    public async Task<IActionResult> UpdateFaculty(int id, FacultyRequest request)
    {
        AdminFacultyResponse faculty = await adminCatalogService.UpdateFacultyAsync(id, request, HttpContext.User.GetUserId(), GetEmail());
        return Ok(faculty);
    }

    [HttpDelete("faculties/{id:int}")]
    public async Task<IActionResult> DeleteFaculty(int id)
    {
        await adminCatalogService.DeleteFacultyAsync(id, HttpContext.User.GetUserId(), GetEmail());
        return NoContent();
    }

    // ===== Subjects =====

    [HttpGet("subjects")]
    public async Task<IActionResult> GetSubjects()
    {
        List<AdminSubjectResponse> subjects = await adminCatalogService.GetSubjectsAsync();
        return Ok(subjects);
    }

    [HttpPost("subjects")]
    public async Task<IActionResult> CreateSubject(SubjectRequest request)
    {
        AdminSubjectResponse subject = await adminCatalogService.CreateSubjectAsync(request, HttpContext.User.GetUserId(), GetEmail());
        return Created("/api/admin/subjects/" + subject.Id, subject);
    }

    [HttpPut("subjects/{id:int}")]
    public async Task<IActionResult> UpdateSubject(int id, SubjectRequest request)
    {
        AdminSubjectResponse subject = await adminCatalogService.UpdateSubjectAsync(id, request, HttpContext.User.GetUserId(), GetEmail());
        return Ok(subject);
    }

    [HttpDelete("subjects/{id:int}")]
    public async Task<IActionResult> DeleteSubject(int id)
    {
        await adminCatalogService.DeleteSubjectAsync(id, HttpContext.User.GetUserId(), GetEmail());
        return NoContent();
    }

    private string? GetEmail()
    {
        return HttpContext.User.FindFirstValue(ClaimTypes.Email);
    }
}
