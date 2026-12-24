using Microsoft.Extensions.Options;
using Notix.Api.Configuration;
using Notix.Api.Exceptions.Common;
using Notix.Api.Services.Common;
using Notix.Api.Services.Interfaces;
using Stripe;
using Stripe.Checkout;

namespace Notix.Api.Services.Implementations;

public class StripePaymentService : IPaymentService
{
    private const string Currency = "ron";
    private const string PaidStatus = "paid";

    private readonly StripeOptions stripeOptions;
    private readonly AppOptions appOptions;

    public StripePaymentService(IOptions<StripeOptions> stripeOptions, IOptions<AppOptions> appOptions)
    {
        this.stripeOptions = stripeOptions.Value;
        this.appOptions = appOptions.Value;
    }

    public async Task<CheckoutSession> CreateCheckoutSessionAsync(int orderId, int buyerId, List<PaymentItem> items)
    {
        List<SessionLineItemOptions> lineItems = new List<SessionLineItemOptions>();
        foreach (PaymentItem item in items)
        {
            lineItems.Add(new SessionLineItemOptions
            {
                Quantity = 1,
                PriceData = new SessionLineItemPriceDataOptions
                {
                    Currency = Currency,
                    UnitAmount = item.Price,
                    ProductData = new SessionLineItemPriceDataProductDataOptions
                    {
                        Name = item.Name
                    }
                }
            });
        }

        string baseUrl = appOptions.BaseUrl.TrimEnd('/');

        SessionCreateOptions options = new SessionCreateOptions
        {
            Mode = "payment",
            LineItems = lineItems,
            ClientReferenceId = buyerId.ToString(),
            Metadata = new Dictionary<string, string>
            {
                { "orderId", orderId.ToString() }
            },
            SuccessUrl = baseUrl + "/checkout-success.html?session_id={CHECKOUT_SESSION_ID}",
            CancelUrl = baseUrl + "/checkout-cancel.html"
        };

        StripeClient client = CreateClient();
        Session session = await client.V1.Checkout.Sessions.CreateAsync(options);

        return new CheckoutSession(session.Id, session.Url);
    }

    public async Task<bool> IsSessionPaidAsync(string sessionId)
    {
        StripeClient client = CreateClient();
        Session session = await client.V1.Checkout.Sessions.GetAsync(sessionId);

        return session.PaymentStatus == PaidStatus;
    }

    public PaymentEvent ReadWebhookEvent(string json, string signature)
    {
        if (string.IsNullOrWhiteSpace(stripeOptions.WebhookSecret))
        {
            throw new PaymentException("Payment notifications are not configured.");
        }

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(json, signature, stripeOptions.WebhookSecret, throwOnApiVersionMismatch: false);
        }
        catch (StripeException)
        {
            throw new ValidationException("Invalid webhook signature.");
        }

        Session? session = stripeEvent.Data.Object as Session;
        if (session == null)
        {
            return new PaymentEvent(PaymentEventType.Other, null);
        }

        if (stripeEvent.Type == EventTypes.CheckoutSessionCompleted && session.PaymentStatus == PaidStatus)
        {
            return new PaymentEvent(PaymentEventType.SessionPaid, session.Id);
        }

        if (stripeEvent.Type == EventTypes.CheckoutSessionExpired)
        {
            return new PaymentEvent(PaymentEventType.SessionExpired, session.Id);
        }

        return new PaymentEvent(PaymentEventType.Other, session.Id);
    }

    private StripeClient CreateClient()
    {
        if (string.IsNullOrWhiteSpace(stripeOptions.SecretKey))
        {
            throw new PaymentException("Payments are not configured.");
        }

        return new StripeClient(stripeOptions.SecretKey);
    }
}
