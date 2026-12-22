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

    private StripeClient CreateClient()
    {
        if (string.IsNullOrWhiteSpace(stripeOptions.SecretKey))
        {
            throw new PaymentException("Payments are not configured.");
        }

        return new StripeClient(stripeOptions.SecretKey);
    }
}
