using Notix.Api.Services.Common;

namespace Notix.Api.Services.Interfaces;

public interface IOrderService
{
    Task<CheckoutResult> CheckoutAsync(int buyerId, string? buyerEmail);
}
