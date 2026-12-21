using Notix.Api.Repositories.Common;

namespace Notix.Api.Models.Dtos.Seller;

public sealed record SellerMaterialListItem(
    int Id,
    string Title,
    string Status,
    string? RejectionReason,
    bool IsDeleted,
    int Price,
    DateTime CreatedAt,
    int Sales,
    int Revenue)
{
    public static SellerMaterialListItem FromSummary(SellerMaterialSummary summary)
    {
        return new SellerMaterialListItem(
            Id: summary.Id,
            Title: summary.Title,
            Status: summary.Status.ToString(),
            RejectionReason: summary.RejectionReason,
            IsDeleted: summary.IsDeleted,
            Price: summary.Price,
            CreatedAt: summary.CreatedAt,
            Sales: summary.Sales,
            Revenue: summary.Revenue);
    }
}
