using Notix.Api.Exceptions.Common;
using Notix.Api.Logging;
using Notix.Api.Models.Dtos.Catalog;
using Notix.Api.Models.Dtos.Reviews;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Interfaces;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Services.Implementations;

public class ReviewService : IReviewService
{
    private const int MaxCommentLength = 1000;

    private readonly IReviewRepository reviewRepository;
    private readonly IMaterialRepository materialRepository;
    private readonly IOrderRepository orderRepository;
    private readonly IUserRepository userRepository;
    private readonly IActivityLogger activityLogger;

    public ReviewService(
        IReviewRepository reviewRepository,
        IMaterialRepository materialRepository,
        IOrderRepository orderRepository,
        IUserRepository userRepository,
        IActivityLogger activityLogger)
    {
        this.reviewRepository = reviewRepository;
        this.materialRepository = materialRepository;
        this.orderRepository = orderRepository;
        this.userRepository = userRepository;
        this.activityLogger = activityLogger;
    }

    public async Task<ReviewResponse> CreateAsync(int materialId, int buyerId, string? buyerEmail, CreateReviewRequest request)
    {
        string? comment = CleanComment(request.Comment);

        Dictionary<string, string> errors = new Dictionary<string, string>();
        if (request.Rating < 1 || request.Rating > 5)
        {
            errors["rating"] = "The rating must be between 1 and 5.";
        }

        if (comment != null && comment.Length > MaxCommentLength)
        {
            errors["comment"] = "The comment can have at most 1000 characters.";
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("The submitted data is not valid.", errors);
        }

        Material? material = await materialRepository.GetByIdAsync(materialId);
        if (material == null)
        {
            throw new NotFoundException("Material not found.");
        }

        if (material.SellerId == buyerId)
        {
            throw new ValidationException("You cannot review your own material.");
        }

        bool hasBought = await orderRepository.HasPurchasedAsync(buyerId, materialId);
        if (!hasBought)
        {
            throw new ForbiddenException("Only buyers of this material can review it.");
        }

        bool alreadyReviewed = await reviewRepository.ExistsAsync(materialId, buyerId);
        if (alreadyReviewed)
        {
            throw new ConflictException("You have already reviewed this material.");
        }

        User? buyer = await userRepository.GetByIdAsync(buyerId);
        if (buyer == null)
        {
            throw new NotFoundException("User not found.");
        }

        Review review = new Review
        {
            MaterialId = materialId,
            BuyerId = buyerId,
            Buyer = buyer,
            Rating = request.Rating,
            Comment = comment
        };

        await reviewRepository.AddAsync(review);
        await reviewRepository.SaveChangesAsync();

        activityLogger.Log(ActivityAction.ReviewCreated, buyerId, buyerEmail, "Material " + materialId + ", rating " + request.Rating);

        return ReviewResponse.FromReview(review);
    }

    private static string? CleanComment(string? comment)
    {
        if (string.IsNullOrWhiteSpace(comment))
        {
            return null;
        }

        return comment.Trim();
    }
}
