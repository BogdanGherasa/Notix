namespace Notix.Api.Models.Dtos.Seller;

public sealed class MaterialFormRequest
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int SubjectId { get; set; }
    public int CategoryId { get; set; }
    public string Price { get; set; } = string.Empty;
    public string? Tags { get; set; }

    public IFormFile? Pdf { get; set; }
    public IFormFile? Cover { get; set; }
    public List<IFormFile> Previews { get; set; } = new List<IFormFile>();
}
