using Notix.Api.Models.Entities;

namespace Notix.Api.Models.Dtos.Lookups;

public sealed record CategoryResponse(int Id, string Name, string Slug)
{
    public static CategoryResponse FromCategory(Category category)
    {
        return new CategoryResponse(
            Id: category.Id,
            Name: category.Name,
            Slug: category.Slug);
    }
}
