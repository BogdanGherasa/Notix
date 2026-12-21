using Notix.Api.Models.Entities;

namespace Notix.Api.Models.Dtos.Seller;

public sealed record SellerMaterialResponse(
    int Id,
    string Title,
    string Description,
    int Price,
    int UniversityId,
    int FacultyId,
    int SubjectId,
    int CategoryId,
    List<string> Tags,
    string Status,
    string? RejectionReason,
    bool IsDeleted,
    int PageCount,
    string CoverUrl,
    List<string> PreviewUrls)
{
    public static SellerMaterialResponse FromMaterial(Material material)
    {
        List<string> tags = new List<string>();
        foreach (MaterialTag materialTag in material.MaterialTags)
        {
            tags.Add(materialTag.Tag.Name);
        }

        List<string> previewUrls = new List<string>();
        foreach (MaterialPreview preview in material.Previews)
        {
            previewUrls.Add("/api/materials/" + material.Id + "/previews/" + preview.SortOrder);
        }

        return new SellerMaterialResponse(
            Id: material.Id,
            Title: material.Title,
            Description: material.Description,
            Price: material.Price,
            UniversityId: material.Subject.Faculty.UniversityId,
            FacultyId: material.Subject.FacultyId,
            SubjectId: material.SubjectId,
            CategoryId: material.CategoryId,
            Tags: tags,
            Status: material.Status.ToString(),
            RejectionReason: material.RejectionReason,
            IsDeleted: material.IsDeleted,
            PageCount: material.PageCount,
            CoverUrl: "/api/materials/" + material.Id + "/cover",
            PreviewUrls: previewUrls);
    }
}
