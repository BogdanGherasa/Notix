using Notix.Api.Models.Entities;
using Notix.Api.Repositories.Common;

namespace Notix.Api.Models.Dtos.Catalog;

public sealed record ViewerInfo(bool IsAuthor, bool Owned, bool InCart, bool CanBuy, bool CanReview);

public sealed record MaterialDetailsResponse(
    int Id,
    string Title,
    string Description,
    string Status,
    int PriceBani,
    int PageCount,
    long FileSizeBytes,
    string CategoryName,
    string SubjectName,
    int StudyYear,
    string FacultyName,
    string UniversityName,
    string SellerName,
    List<string> Tags,
    double? AverageRating,
    int ReviewCount,
    string CoverUrl,
    List<string> PreviewUrls,
    ViewerInfo Viewer)
{
    public static MaterialDetailsResponse FromMaterial(Material material, RatingSummary rating, ViewerInfo viewer)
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

        double? averageRating = null;
        if (rating.Average != null)
        {
            averageRating = Math.Round(rating.Average.Value, 1);
        }

        return new MaterialDetailsResponse(
            Id: material.Id,
            Title: material.Title,
            Description: material.Description,
            Status: material.Status.ToString(),
            PriceBani: material.PriceBani,
            PageCount: material.PageCount,
            FileSizeBytes: material.FileSizeBytes,
            CategoryName: material.Category.Name,
            SubjectName: material.Subject.Name,
            StudyYear: material.Subject.StudyYear,
            FacultyName: material.Subject.Faculty.Name,
            UniversityName: material.Subject.Faculty.University.Name,
            SellerName: material.Seller.DisplayName,
            Tags: tags,
            AverageRating: averageRating,
            ReviewCount: rating.Count,
            CoverUrl: "/api/materials/" + material.Id + "/cover",
            PreviewUrls: previewUrls,
            Viewer: viewer);
    }
}
