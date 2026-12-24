namespace Notix.Api.Models.Dtos.Admin;

public sealed class RejectMaterialRequest
{
    public string Reason { get; init; } = string.Empty;
}
