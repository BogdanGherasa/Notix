using Notix.Api.Models.Entities;

namespace Notix.Api.Models.Dtos.Admin;

public sealed record AdminUniversityResponse(int Id, string Name, string City)
{
    public static AdminUniversityResponse FromUniversity(University university)
    {
        return new AdminUniversityResponse(
            Id: university.Id,
            Name: university.Name,
            City: university.City);
    }
}
