using Notix.Api.Models.Entities;

namespace Notix.Api.Models.Dtos.Admin;

public sealed record AdminMaterialListItem(
    int Id,
    string Title,
    string Description,
    string SellerName,
    string SellerEmail,
    int CategoryId,
    string CategoryName,
    int SubjectId,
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
            Description: material.Description,
            SellerName: material.Seller.DisplayName,
            SellerEmail: material.Seller.Email,
            CategoryId: material.CategoryId,
            CategoryName: material.Category.Name,
            SubjectId: material.SubjectId,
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
