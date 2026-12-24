namespace Notix.Api.Models.Dtos.Reviews;

public sealed class CreateReviewRequest
{
    public int Rating { get; init; }
    public string? Comment { get; init; }
}
