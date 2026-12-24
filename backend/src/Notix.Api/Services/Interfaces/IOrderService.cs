using Notix.Api.Services.Common;

namespace Notix.Api.Services.Interfaces;

public interface IOrderService
{
    Task<CheckoutResult> CheckoutAsync(int buyerId, string? buyerEmail);

    Task<string> ConfirmFromReturnAsync(int buyerId, string? sessionId);

    Task HandleWebhookAsync(string json, string signature);
}
