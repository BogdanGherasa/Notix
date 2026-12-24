using Notix.Api.Exceptions.Common;
using Notix.Api.Logging;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Interfaces;
using Notix.Api.Services.Common;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Services.Implementations;

public class OrderService : IOrderService
{
    private readonly ICartRepository cartRepository;
    private readonly IOrderRepository orderRepository;
    private readonly IPaymentService paymentService;
    private readonly IActivityLogger activityLogger;

    public OrderService(
        ICartRepository cartRepository,
        IOrderRepository orderRepository,
        IPaymentService paymentService,
        IActivityLogger activityLogger)
    {
        this.cartRepository = cartRepository;
        this.orderRepository = orderRepository;
        this.paymentService = paymentService;
        this.activityLogger = activityLogger;
    }

    public async Task<CheckoutResult> CheckoutAsync(int buyerId, string? buyerEmail)
    {
        List<CartItem> cartItems = await cartRepository.GetItemsAsync(buyerId);
        if (cartItems.Count == 0)
        {
            throw new ValidationException("Your cart is empty.");
        }

        List<int> removedIds = new List<int>();
        Dictionary<string, string> removedMaterials = new Dictionary<string, string>();
        foreach (CartItem cartItem in cartItems)
        {
            bool canBuy = await CanBuyAsync(buyerId, cartItem.Material);
            if (!canBuy)
            {
                removedIds.Add(cartItem.MaterialId);
                removedMaterials[cartItem.MaterialId.ToString()] = cartItem.Material.Title;
            }
        }

        if (removedIds.Count > 0)
        {
            await cartRepository.RemoveItemsAsync(buyerId, removedIds);
            await cartRepository.SaveChangesAsync();

            return new CheckoutResult(true, null, removedMaterials);
        }

        Order order = new Order
        {
            BuyerId = buyerId,
            Status = OrderStatus.Pending
        };

        List<PaymentItem> paymentItems = new List<PaymentItem>();
        foreach (CartItem cartItem in cartItems)
        {
            order.Items.Add(new OrderItem
            {
                MaterialId = cartItem.MaterialId,
                UnitPrice = cartItem.Material.Price
            });

            paymentItems.Add(new PaymentItem(cartItem.Material.Title, cartItem.Material.Price));
        }

        await orderRepository.AddAsync(order);
        await orderRepository.SaveChangesAsync();

        CheckoutSession session;
        try
        {
            session = await paymentService.CreateCheckoutSessionAsync(order.Id, buyerId, paymentItems);
        }
        catch
        {
            order.Status = OrderStatus.Canceled;
            await orderRepository.SaveChangesAsync();
            throw;
        }

        order.StripeSessionId = session.SessionId;
        await orderRepository.SaveChangesAsync();

        activityLogger.Log(ActivityAction.OrderCreated, buyerId, buyerEmail, "Order " + order.Id);

        return new CheckoutResult(false, session.Url, removedMaterials);
    }

    public async Task<string> ConfirmFromReturnAsync(int buyerId, string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            throw new ValidationException("The payment session is missing.");
        }

        Order? order = await orderRepository.GetByStripeSessionIdAsync(sessionId);
        if (order == null || order.BuyerId != buyerId)
        {
            throw new NotFoundException("Order not found.");
        }

        if (order.Status == OrderStatus.Pending)
        {
            bool isPaid = await paymentService.IsSessionPaidAsync(sessionId);
            if (isPaid)
            {
                await MarkAsPaidAsync(order);
            }
        }

        return order.Status.ToString();
    }

    public async Task HandleWebhookAsync(string json, string signature)
    {
        PaymentEvent paymentEvent = paymentService.ReadWebhookEvent(json, signature);
        if (paymentEvent.SessionId == null)
        {
            return;
        }

        Order? order = await orderRepository.GetByStripeSessionIdAsync(paymentEvent.SessionId);
        if (order == null)
        {
            return;
        }

        if (paymentEvent.Type == PaymentEventType.SessionPaid)
        {
            await MarkAsPaidAsync(order);
        }
        else if (paymentEvent.Type == PaymentEventType.SessionExpired)
        {
            await MarkAsCanceledAsync(order);
        }
    }

    private async Task MarkAsPaidAsync(Order order)
    {
        if (order.Status == OrderStatus.Paid)
        {
            return;
        }

        order.Status = OrderStatus.Paid;
        order.PaidAt = DateTime.UtcNow;

        List<int> materialIds = new List<int>();
        foreach (OrderItem item in order.Items)
        {
            materialIds.Add(item.MaterialId);
        }

        await cartRepository.RemoveItemsAsync(order.BuyerId, materialIds);
        await orderRepository.SaveChangesAsync();

        activityLogger.Log(ActivityAction.OrderPaid, order.BuyerId, null, "Order " + order.Id);
    }

    private async Task MarkAsCanceledAsync(Order order)
    {
        if (order.Status != OrderStatus.Pending)
        {
            return;
        }

        order.Status = OrderStatus.Canceled;
        await orderRepository.SaveChangesAsync();
    }

    private async Task<bool> CanBuyAsync(int buyerId, Material material)
    {
        if (material.Status != MaterialStatus.Approved || material.IsDeleted)
        {
            return false;
        }

        if (material.SellerId == buyerId)
        {
            return false;
        }

        bool alreadyBought = await orderRepository.HasPurchasedAsync(buyerId, material.Id);
        if (alreadyBought)
        {
            return false;
        }

        return true;
    }
}
