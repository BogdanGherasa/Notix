using Notix.Api.Models.Entities;

namespace Notix.Api.Models.Dtos.Admin;

public sealed record AdminMaterialListItem(
    int Id,
    string Title,
    string SellerName,
    string SellerEmail,
    string CategoryName,
    string SubjectName,
    string UniversityName,
    int Price,
    int PageCount,
    string Status,
    string? RejectionReason,
    bool IsDeleted,
    DateTime CreatedAt)
{
    public static AdminMaterialListItem FromMaterial(Material material)
    {
        return new AdminMaterialListItem(
            Id: material.Id,
            Title: material.Title,
            SellerName: material.Seller.DisplayName,
            SellerEmail: material.Seller.Email,
            CategoryName: material.Category.Name,
            SubjectName: material.Subject.Name,
            UniversityName: material.Subject.Faculty.University.Name,
            Price: material.Price,
            PageCount: material.PageCount,
            Status: material.Status.ToString(),
            RejectionReason: material.RejectionReason,
            IsDeleted: material.IsDeleted,
            CreatedAt: material.CreatedAt);
    }
}
