using Notix.Api.Models.Entities;

namespace Notix.Api.Models.Dtos.Catalog;

public sealed record ReviewResponse(int Id, string AuthorName, int Rating, string? Comment, DateTime CreatedAt)
{
    public static ReviewResponse FromReview(Review review)
    {
        return new ReviewResponse(
            Id: review.Id,
            AuthorName: review.Buyer.DisplayName,
            Rating: review.Rating,
            Comment: review.Comment,
            CreatedAt: review.CreatedAt);
    }
}
