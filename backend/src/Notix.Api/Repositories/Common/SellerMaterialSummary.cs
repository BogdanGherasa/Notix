using Notix.Api.Models.Enums;

namespace Notix.Api.Repositories.Common;

public record SellerMaterialSummary(
    int Id,
    string Title,
    MaterialStatus Status,
    string? RejectionReason,
    bool IsDeleted,
    int Price,
    DateTime CreatedAt,
    int Sales,
    int Revenue);
