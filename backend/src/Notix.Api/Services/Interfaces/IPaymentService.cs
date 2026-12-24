using Notix.Api.Services.Common;

namespace Notix.Api.Services.Interfaces;

public interface IPaymentService
{
    Task<CheckoutSession> CreateCheckoutSessionAsync(int orderId, int buyerId, List<PaymentItem> items);

    Task<bool> IsSessionPaidAsync(string sessionId);

    PaymentEvent ReadWebhookEvent(string json, string signature);
}
