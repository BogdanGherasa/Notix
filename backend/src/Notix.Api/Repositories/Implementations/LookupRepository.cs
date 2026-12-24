using Microsoft.EntityFrameworkCore;
using Notix.Api.Data;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Common;
using Notix.Api.Repositories.Interfaces;

namespace Notix.Api.Repositories.Implementations;

public class LookupRepository(NotixDbContext db) : ILookupRepository
{
    public Task<List<Category>> GetCategoriesAsync() => db.Categories
        .OrderBy(c => c.Name)
        .AsNoTracking()
        .ToListAsync();

    public Task<List<University>> GetUniversitiesWithFacultiesAndSubjectsAsync() => db.Universities
        .Include(u => u.Faculties.OrderBy(f => f.Name))
        .ThenInclude(f => f.Subjects.OrderBy(s => s.StudyYear).ThenBy(s => s.Name))
        .OrderBy(u => u.Name)
        .AsSplitQuery()
        .AsNoTracking()
        .ToListAsync();

    public Task<Subject?> GetSubjectAsync(int subjectId) => db.Subjects
        .Include(s => s.Faculty).ThenInclude(f => f.University)
        .AsNoTracking()
        .FirstOrDefaultAsync(s => s.Id == subjectId);

    public Task<bool> CategoryExistsAsync(int categoryId) =>
        db.Categories.AnyAsync(c => c.Id == categoryId);

    public async Task<SiteStats> GetSiteStatsAsync()
    {
        int materials = await db.Materials.CountAsync(m => m.Status == MaterialStatus.Approved && !m.IsDeleted);
        int universities = await db.Universities.CountAsync();
        int sellers = await db.Users.CountAsync(u => u.Role == UserRole.Seller);
        int sales = await db.OrderItems.CountAsync(i => i.Order.Status == OrderStatus.Paid);

        return new SiteStats(materials, universities, sellers, sales);
    }

    public Task<List<University>> GetUniversitiesAsync() => db.Universities
        .OrderBy(u => u.Name)
        .AsNoTracking()
        .ToListAsync();

    public Task<List<Faculty>> GetFacultiesAsync() => db.Faculties
        .Include(f => f.University)
        .OrderBy(f => f.University.Name)
        .ThenBy(f => f.Name)
        .AsNoTracking()
        .ToListAsync();

    public Task<List<Subject>> GetSubjectsAsync() => db.Subjects
        .Include(s => s.Faculty).ThenInclude(f => f.University)
        .OrderBy(s => s.Faculty.University.Name)
        .ThenBy(s => s.Faculty.Name)
        .ThenBy(s => s.StudyYear)
        .ThenBy(s => s.Name)
        .AsNoTracking()
        .ToListAsync();

    public Task<Faculty?> GetFacultyAsync(int facultyId) => db.Faculties
        .Include(f => f.University)
        .AsNoTracking()
        .FirstOrDefaultAsync(f => f.Id == facultyId);

    public Task<bool> CategoryHasMaterialsAsync(int categoryId) =>
        db.Materials.AnyAsync(m => m.CategoryId == categoryId);

    public Task<bool> UniversityHasFacultiesAsync(int universityId) =>
        db.Faculties.AnyAsync(f => f.UniversityId == universityId);

    public Task<bool> FacultyHasSubjectsAsync(int facultyId) =>
        db.Subjects.AnyAsync(s => s.FacultyId == facultyId);

    public Task<bool> SubjectHasMaterialsAsync(int subjectId) =>
        db.Materials.AnyAsync(m => m.SubjectId == subjectId);
}
