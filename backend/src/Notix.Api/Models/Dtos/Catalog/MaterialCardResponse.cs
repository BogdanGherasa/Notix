using Notix.Api.Models.Entities;

namespace Notix.Api.Models.Dtos.Catalog;

public sealed record MaterialCardResponse(
    int Id,
    string Title,
    int PriceBani,
    string CategoryName,
    string SubjectName,
    int StudyYear,
    string FacultyName,
    string UniversityName,
    string CoverUrl)
{
    public static MaterialCardResponse FromMaterial(Material material)
    {
        return new MaterialCardResponse(
            Id: material.Id,
            Title: material.Title,
            PriceBani: material.PriceBani,
            CategoryName: material.Category.Name,
            SubjectName: material.Subject.Name,
            StudyYear: material.Subject.StudyYear,
            FacultyName: material.Subject.Faculty.Name,
            UniversityName: material.Subject.Faculty.University.Name,
            CoverUrl: "/api/materials/" + material.Id + "/cover");
    }
}
