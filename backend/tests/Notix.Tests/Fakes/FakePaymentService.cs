using Notix.Api.Services.Common;
using Notix.Api.Services.Interfaces;

namespace Notix.Tests.Fakes;

public class FakePaymentService : IPaymentService
{
    public bool SessionIsPaid { get; set; }

    public int PaidChecks { get; private set; }

    public Task<CheckoutSession> CreateCheckoutSessionAsync(int orderId, int buyerId, List<PaymentItem> items)
    {
        CheckoutSession session = new CheckoutSession("cs_test_" + orderId, "https://checkout.test/" + orderId);
        return Task.FromResult(session);
    }

    public Task<bool> IsSessionPaidAsync(string sessionId)
    {
        PaidChecks++;
        return Task.FromResult(SessionIsPaid);
    }

    public PaymentEvent ReadWebhookEvent(string json, string signature)
    {
        throw new NotSupportedException("Webhooks are not used in these tests.");
    }
}
