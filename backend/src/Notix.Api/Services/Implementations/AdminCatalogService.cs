using Notix.Api.Exceptions.Common;
using Notix.Api.Logging;
using Notix.Api.Models.Dtos.Admin;
using Notix.Api.Models.Dtos.Lookups;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Interfaces;
using Notix.Api.Services.Common;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Services.Implementations;

public class AdminCatalogService : IAdminCatalogService
{
    private readonly ILookupRepository lookupRepository;
    private readonly IRepository<Category> categoryRepository;
    private readonly IRepository<University> universityRepository;
    private readonly IRepository<Faculty> facultyRepository;
    private readonly IRepository<Subject> subjectRepository;
    private readonly IActivityLogger activityLogger;

    public AdminCatalogService(
        ILookupRepository lookupRepository,
        IRepository<Category> categoryRepository,
        IRepository<University> universityRepository,
        IRepository<Faculty> facultyRepository,
        IRepository<Subject> subjectRepository,
        IActivityLogger activityLogger)
    {
        this.lookupRepository = lookupRepository;
        this.categoryRepository = categoryRepository;
        this.universityRepository = universityRepository;
        this.facultyRepository = facultyRepository;
        this.subjectRepository = subjectRepository;
        this.activityLogger = activityLogger;
    }

    // ===== Categories =====

    public async Task<List<CategoryResponse>> GetCategoriesAsync()
    {
        List<Category> categories = await lookupRepository.GetCategoriesAsync();
        return categories.Select(CategoryResponse.FromCategory).ToList();
    }

    public async Task<CategoryResponse> CreateCategoryAsync(CategoryRequest request, int adminId, string? adminEmail)
    {
        string name = ValidateCategory(request);

        Category category = new Category
        {
            Name = name,
            Slug = SlugHelper.Create(name, "category")
        };

        await categoryRepository.AddAsync(category);
        await categoryRepository.SaveChangesAsync();

        LogChange(adminId, adminEmail, "Category " + category.Id + " created");
        return CategoryResponse.FromCategory(category);
    }

    public async Task<CategoryResponse> UpdateCategoryAsync(int categoryId, CategoryRequest request, int adminId, string? adminEmail)
    {
        string name = ValidateCategory(request);

        Category? category = await categoryRepository.GetByIdAsync(categoryId);
        if (category == null)
        {
            throw new NotFoundException("Category not found.");
        }

        category.Name = name;
        category.Slug = SlugHelper.Create(name, "category");
        await categoryRepository.SaveChangesAsync();

        LogChange(adminId, adminEmail, "Category " + category.Id + " updated");
        return CategoryResponse.FromCategory(category);
    }

    public async Task DeleteCategoryAsync(int categoryId, int adminId, string? adminEmail)
    {
        Category? category = await categoryRepository.GetByIdAsync(categoryId);
        if (category == null)
        {
            throw new NotFoundException("Category not found.");
        }

        bool hasMaterials = await lookupRepository.CategoryHasMaterialsAsync(categoryId);
        if (hasMaterials)
        {
            throw new ConflictException("This category has materials and cannot be deleted.");
        }

        categoryRepository.Remove(category);
        await categoryRepository.SaveChangesAsync();

        LogChange(adminId, adminEmail, "Category " + categoryId + " deleted");
    }

    // ===== Universities =====

    public async Task<List<AdminUniversityResponse>> GetUniversitiesAsync()
    {
        List<University> universities = await lookupRepository.GetUniversitiesAsync();
        return universities.Select(AdminUniversityResponse.FromUniversity).ToList();
    }

    public async Task<AdminUniversityResponse> CreateUniversityAsync(UniversityRequest request, int adminId, string? adminEmail)
    {
        ValidateUniversity(request, out string name, out string city);

        University university = new University
        {
            Name = name,
            City = city
        };

        await universityRepository.AddAsync(university);
        await universityRepository.SaveChangesAsync();

        LogChange(adminId, adminEmail, "University " + university.Id + " created");
        return AdminUniversityResponse.FromUniversity(university);
    }

    public async Task<AdminUniversityResponse> UpdateUniversityAsync(int universityId, UniversityRequest request, int adminId, string? adminEmail)
    {
        ValidateUniversity(request, out string name, out string city);

        University? university = await universityRepository.GetByIdAsync(universityId);
        if (university == null)
        {
            throw new NotFoundException("University not found.");
        }

        university.Name = name;
        university.City = city;
        await universityRepository.SaveChangesAsync();

        LogChange(adminId, adminEmail, "University " + university.Id + " updated");
        return AdminUniversityResponse.FromUniversity(university);
    }

    public async Task DeleteUniversityAsync(int universityId, int adminId, string? adminEmail)
    {
        University? university = await universityRepository.GetByIdAsync(universityId);
        if (university == null)
        {
            throw new NotFoundException("University not found.");
        }

        bool hasFaculties = await lookupRepository.UniversityHasFacultiesAsync(universityId);
        if (hasFaculties)
        {
            throw new ConflictException("This university has faculties and cannot be deleted.");
        }

        universityRepository.Remove(university);
        await universityRepository.SaveChangesAsync();

        LogChange(adminId, adminEmail, "University " + universityId + " deleted");
    }

    // ===== Faculties =====

    public async Task<List<AdminFacultyResponse>> GetFacultiesAsync()
    {
        List<Faculty> faculties = await lookupRepository.GetFacultiesAsync();

        List<AdminFacultyResponse> result = new List<AdminFacultyResponse>();
        foreach (Faculty faculty in faculties)
        {
            result.Add(AdminFacultyResponse.FromFaculty(faculty, faculty.University));
        }

        return result;
    }

    public async Task<AdminFacultyResponse> CreateFacultyAsync(FacultyRequest request, int adminId, string? adminEmail)
    {
        University university = await ValidateFacultyAsync(request);

        Faculty faculty = new Faculty
        {
            UniversityId = university.Id,
            Name = request.Name.Trim()
        };

        await facultyRepository.AddAsync(faculty);
        await facultyRepository.SaveChangesAsync();

        LogChange(adminId, adminEmail, "Faculty " + faculty.Id + " created");
        return AdminFacultyResponse.FromFaculty(faculty, university);
    }

    public async Task<AdminFacultyResponse> UpdateFacultyAsync(int facultyId, FacultyRequest request, int adminId, string? adminEmail)
    {
        University university = await ValidateFacultyAsync(request);

        Faculty? faculty = await facultyRepository.GetByIdAsync(facultyId);
        if (faculty == null)
        {
            throw new NotFoundException("Faculty not found.");
        }

        faculty.UniversityId = university.Id;
        faculty.Name = request.Name.Trim();
        await facultyRepository.SaveChangesAsync();

        LogChange(adminId, adminEmail, "Faculty " + faculty.Id + " updated");
        return AdminFacultyResponse.FromFaculty(faculty, university);
    }

    public async Task DeleteFacultyAsync(int facultyId, int adminId, string? adminEmail)
    {
        Faculty? faculty = await facultyRepository.GetByIdAsync(facultyId);
        if (faculty == null)
        {
            throw new NotFoundException("Faculty not found.");
        }

        bool hasSubjects = await lookupRepository.FacultyHasSubjectsAsync(facultyId);
        if (hasSubjects)
        {
            throw new ConflictException("This faculty has subjects and cannot be deleted.");
        }

        facultyRepository.Remove(faculty);
        await facultyRepository.SaveChangesAsync();

        LogChange(adminId, adminEmail, "Faculty " + facultyId + " deleted");
    }

    // ===== Subjects =====

    public async Task<List<AdminSubjectResponse>> GetSubjectsAsync()
    {
        List<Subject> subjects = await lookupRepository.GetSubjectsAsync();

        List<AdminSubjectResponse> result = new List<AdminSubjectResponse>();
        foreach (Subject subject in subjects)
        {
            result.Add(AdminSubjectResponse.FromSubject(subject, subject.Faculty));
        }

        return result;
    }

    public async Task<AdminSubjectResponse> CreateSubjectAsync(SubjectRequest request, int adminId, string? adminEmail)
    {
        Faculty faculty = await ValidateSubjectAsync(request);

        Subject subject = new Subject
        {
            FacultyId = faculty.Id,
            Name = request.Name.Trim(),
            StudyYear = request.StudyYear
        };

        await subjectRepository.AddAsync(subject);
        await subjectRepository.SaveChangesAsync();

        LogChange(adminId, adminEmail, "Subject " + subject.Id + " created");
        return AdminSubjectResponse.FromSubject(subject, faculty);
    }

    public async Task<AdminSubjectResponse> UpdateSubjectAsync(int subjectId, SubjectRequest request, int adminId, string? adminEmail)
    {
        Faculty faculty = await ValidateSubjectAsync(request);

        Subject? subject = await subjectRepository.GetByIdAsync(subjectId);
        if (subject == null)
        {
            throw new NotFoundException("Subject not found.");
        }

        subject.FacultyId = faculty.Id;
        subject.Name = request.Name.Trim();
        subject.StudyYear = request.StudyYear;
        await subjectRepository.SaveChangesAsync();

        LogChange(adminId, adminEmail, "Subject " + subject.Id + " updated");
        return AdminSubjectResponse.FromSubject(subject, faculty);
    }

    public async Task DeleteSubjectAsync(int subjectId, int adminId, string? adminEmail)
    {
        Subject? subject = await subjectRepository.GetByIdAsync(subjectId);
        if (subject == null)
        {
            throw new NotFoundException("Subject not found.");
        }

        bool hasMaterials = await lookupRepository.SubjectHasMaterialsAsync(subjectId);
        if (hasMaterials)
        {
            throw new ConflictException("This subject has materials and cannot be deleted.");
        }

        subjectRepository.Remove(subject);
        await subjectRepository.SaveChangesAsync();

        LogChange(adminId, adminEmail, "Subject " + subjectId + " deleted");
    }

    // ===== Validation =====

    private static string ValidateCategory(CategoryRequest request)
    {
        string name = request.Name.Trim();
        if (name.Length < 2 || name.Length > 50)
        {
            Dictionary<string, string> errors = new Dictionary<string, string>();
            errors["name"] = "The name must have 2-50 characters.";
            throw new ValidationException("The submitted data is not valid.", errors);
        }

        return name;
    }

    private static void ValidateUniversity(UniversityRequest request, out string name, out string city)
    {
        Dictionary<string, string> errors = new Dictionary<string, string>();

        name = request.Name.Trim();
        if (name.Length < 2 || name.Length > 150)
        {
            errors["name"] = "The name must have 2-150 characters.";
        }

        city = request.City.Trim();
        if (city.Length < 2 || city.Length > 80)
        {
            errors["city"] = "The city must have 2-80 characters.";
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("The submitted data is not valid.", errors);
        }
    }

    private async Task<University> ValidateFacultyAsync(FacultyRequest request)
    {
        Dictionary<string, string> errors = new Dictionary<string, string>();

        string name = request.Name.Trim();
        if (name.Length < 2 || name.Length > 150)
        {
            errors["name"] = "The name must have 2-150 characters.";
        }

        University? university = await universityRepository.GetByIdAsync(request.UniversityId);
        if (university == null)
        {
            errors["universityId"] = "Choose an existing university.";
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("The submitted data is not valid.", errors);
        }

        return university!;
    }

    private async Task<Faculty> ValidateSubjectAsync(SubjectRequest request)
    {
        Dictionary<string, string> errors = new Dictionary<string, string>();

        string name = request.Name.Trim();
        if (name.Length < 2 || name.Length > 150)
        {
            errors["name"] = "The name must have 2-150 characters.";
        }

        if (request.StudyYear < 1 || request.StudyYear > 6)
        {
            errors["studyYear"] = "The study year must be between 1 and 6.";
        }

        Faculty? faculty = await lookupRepository.GetFacultyAsync(request.FacultyId);
        if (faculty == null)
        {
            errors["facultyId"] = "Choose an existing faculty.";
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("The submitted data is not valid.", errors);
        }

        return faculty!;
    }

    private void LogChange(int adminId, string? adminEmail, string details)
    {
        activityLogger.Log(ActivityAction.CatalogDataChanged, adminId, adminEmail, details);
    }
}
