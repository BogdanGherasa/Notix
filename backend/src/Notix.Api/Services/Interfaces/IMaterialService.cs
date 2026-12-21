using Notix.Api.Models.Dtos.Seller;

namespace Notix.Api.Services.Interfaces;

public interface IMaterialService
{
    Task<List<SellerMaterialListItem>> GetMyMaterialsAsync(int sellerId);

    Task<SellerMaterialResponse> GetMyMaterialAsync(int sellerId, int materialId);

    Task<SellerMaterialResponse> CreateAsync(int sellerId, string? sellerEmail, MaterialFormRequest request);

    Task<SellerMaterialResponse> UpdateAsync(int sellerId, string? sellerEmail, int materialId, MaterialFormRequest request);

    Task DeleteAsync(int sellerId, string? sellerEmail, int materialId);
}
