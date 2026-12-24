namespace Notix.Api.Models.Dtos.Admin;

public sealed class AdminMaterialUpdateRequest
{
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Price { get; init; } = string.Empty;
    public int SubjectId { get; init; }
    public int CategoryId { get; init; }
}
