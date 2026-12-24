using Notix.Api.Models.Entities;

namespace Notix.Api.Models.Dtos.Library;

public sealed record LibraryItemResponse(
    int MaterialId,
    string Title,
    string CategoryName,
    string SubjectName,
    string UniversityName,
    string CoverUrl,
    string DownloadUrl,
    int Price,
    DateTime PurchasedAt,
    bool IsDeleted,
    bool CanReview)
{
    public static LibraryItemResponse FromOrderItem(OrderItem orderItem, bool canReview)
    {
        Material material = orderItem.Material;

        DateTime purchasedAt = orderItem.Order.CreatedAt;
        if (orderItem.Order.PaidAt != null)
        {
            purchasedAt = orderItem.Order.PaidAt.Value;
        }

        return new LibraryItemResponse(
            MaterialId: material.Id,
            Title: material.Title,
            CategoryName: material.Category.Name,
            SubjectName: material.Subject.Name,
            UniversityName: material.Subject.Faculty.University.Name,
            CoverUrl: "/api/materials/" + material.Id + "/cover",
            DownloadUrl: "/api/materials/" + material.Id + "/download",
            Price: orderItem.UnitPrice,
            PurchasedAt: purchasedAt,
            IsDeleted: material.IsDeleted,
            CanReview: canReview);
    }
}
