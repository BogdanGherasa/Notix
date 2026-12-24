using Notix.Api.Models.Dtos.Catalog;
using Notix.Api.Models.Dtos.Reviews;

namespace Notix.Api.Services.Interfaces;

public interface IReviewService
{
    Task<ReviewResponse> CreateAsync(int materialId, int buyerId, string? buyerEmail, CreateReviewRequest request);
}
