using Notix.Api.Models.Dtos.Admin;

namespace Notix.Api.Services.Interfaces;

public interface IAdminMaterialService
{
    Task<List<AdminMaterialListItem>> GetMaterialsAsync(string? status);

    Task ApproveAsync(int materialId, int adminId, string? adminEmail);

    Task RejectAsync(int materialId, int adminId, string? adminEmail, RejectMaterialRequest request);

    Task UpdateAsync(int materialId, int adminId, string? adminEmail, AdminMaterialUpdateRequest request);

    Task DeleteAsync(int materialId, int adminId, string? adminEmail);
}
