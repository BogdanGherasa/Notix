using Notix.Api.Models.Dtos.Catalog;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Common;

namespace Notix.Api.Services.Interfaces;

public interface ICatalogService
{
    Task<PagedResult<MaterialCardResponse>> GetCatalogAsync(CatalogQueryRequest request);

    Task<List<MaterialCardResponse>> GetFeaturedAsync();

    Task<MaterialDetailsResponse> GetDetailsAsync(int materialId, int? userId, UserRole? role);

    Task<List<MaterialCardResponse>> GetSimilarAsync(int materialId, int? userId, UserRole? role);

    Task<List<ReviewResponse>> GetReviewsAsync(int materialId, int? userId, UserRole? role);

    Task<string> GetCoverFileNameAsync(int materialId, int? userId, UserRole? role);

    Task<string> GetPreviewFileNameAsync(int materialId, int sortOrder, int? userId, UserRole? role);
}
