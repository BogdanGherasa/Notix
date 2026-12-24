using Notix.Api.Exceptions.Common;
using Notix.Api.Logging;
using Notix.Api.Models.Dtos.Admin;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Interfaces;
using Notix.Api.Services.Common;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Services.Implementations;

public class AdminMaterialService : IAdminMaterialService
{
    private readonly IMaterialRepository materialRepository;
    private readonly ILookupRepository lookupRepository;
    private readonly IActivityLogger activityLogger;

    public AdminMaterialService(
        IMaterialRepository materialRepository,
        ILookupRepository lookupRepository,
        IActivityLogger activityLogger)
    {
        this.materialRepository = materialRepository;
        this.lookupRepository = lookupRepository;
        this.activityLogger = activityLogger;
    }

    public async Task<List<AdminMaterialListItem>> GetMaterialsAsync(string? status)
    {
        MaterialStatus? statusFilter = ParseStatus(status);
        List<Material> materials = await materialRepository.GetForAdminAsync(statusFilter);

        return materials.Select(AdminMaterialListItem.FromMaterial).ToList();
    }

    public async Task ApproveAsync(int materialId, int adminId, string? adminEmail)
    {
        Material material = await GetExistingMaterialAsync(materialId);

        material.Status = MaterialStatus.Approved;
        material.ApprovedAt = DateTime.UtcNow;
        material.RejectionReason = null;
        await materialRepository.SaveChangesAsync();

        activityLogger.Log(ActivityAction.MaterialApproved, adminId, adminEmail, "Material " + material.Id);
    }

    public async Task RejectAsync(int materialId, int adminId, string? adminEmail, RejectMaterialRequest request)
    {
        string reason = request.Reason.Trim();
        if (reason.Length < 5 || reason.Length > 500)
        {
            Dictionary<string, string> errors = new Dictionary<string, string>();
            errors["reason"] = "The reason must have 5-500 characters.";
            throw new ValidationException("The submitted data is not valid.", errors);
        }

        Material material = await GetExistingMaterialAsync(materialId);

        material.Status = MaterialStatus.Rejected;
        material.RejectionReason = reason;
        material.ApprovedAt = null;
        await materialRepository.SaveChangesAsync();

        activityLogger.Log(ActivityAction.MaterialRejected, adminId, adminEmail, "Material " + material.Id);
    }

    public async Task UpdateAsync(int materialId, int adminId, string? adminEmail, AdminMaterialUpdateRequest request)
    {
        Dictionary<string, string> errors = new Dictionary<string, string>();

        string title = request.Title.Trim();
        if (title.Length < 5 || title.Length > 120)
        {
            errors["title"] = "The title must have 5-120 characters.";
        }

        string description = request.Description.Trim();
        if (description.Length < 20 || description.Length > 3000)
        {
            errors["description"] = "The description must have 20-3000 characters.";
        }

        bool priceIsValid = PriceParser.TryParse(request.Price, out int price);
        if (!priceIsValid)
        {
            errors["price"] = PriceParser.ErrorMessage;
        }

        Subject? subject = await lookupRepository.GetSubjectAsync(request.SubjectId);
        if (subject == null)
        {
            errors["subjectId"] = "Choose an existing subject.";
        }

        bool categoryExists = await lookupRepository.CategoryExistsAsync(request.CategoryId);
        if (!categoryExists)
        {
            errors["categoryId"] = "Choose an existing category.";
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("The submitted data is not valid.", errors);
        }

        Material material = await GetExistingMaterialAsync(materialId);

        material.Title = title;
        material.Description = description;
        material.Price = price;
        material.SubjectId = request.SubjectId;
        material.CategoryId = request.CategoryId;
        await materialRepository.SaveChangesAsync();

        activityLogger.Log(ActivityAction.MaterialUpdated, adminId, adminEmail, "Material " + material.Id + " (by admin)");
    }

    public async Task DeleteAsync(int materialId, int adminId, string? adminEmail)
    {
        Material material = await GetExistingMaterialAsync(materialId);

        material.IsDeleted = true;
        await materialRepository.SaveChangesAsync();

        activityLogger.Log(ActivityAction.MaterialDeleted, adminId, adminEmail, "Material " + material.Id + " (by admin)");
    }

    private async Task<Material> GetExistingMaterialAsync(int materialId)
    {
        Material? material = await materialRepository.GetByIdAsync(materialId);
        if (material == null || material.IsDeleted)
        {
            throw new NotFoundException("Material not found.");
        }

        return material;
    }

    private static MaterialStatus? ParseStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return null;
        }

        bool isParsed = Enum.TryParse(status, true, out MaterialStatus parsed);
        if (!isParsed || !Enum.IsDefined(parsed))
        {
            throw new ValidationException("Unknown status. Use Pending, Approved or Rejected.");
        }

        return parsed;
    }
}
