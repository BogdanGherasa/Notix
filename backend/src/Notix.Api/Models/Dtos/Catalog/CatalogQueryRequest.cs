namespace Notix.Api.Models.Dtos.Catalog;

public sealed class CatalogQueryRequest
{
    public string? Search { get; set; }
    public int? UniversityId { get; set; }
    public int? FacultyId { get; set; }
    public int? CategoryId { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
}
