using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Implementations;
using Notix.Api.Services.Implementations;
using Notix.Tests.Fakes;
using Notix.Tests.Helpers;

namespace Notix.Tests;

public class OrderServiceTests : IDisposable
{
    private readonly TestDatabase database = new TestDatabase();
    private readonly FakePaymentService paymentService = new FakePaymentService();
    private readonly FakeActivityLogger activityLogger = new FakeActivityLogger();
    private readonly OrderService service;

    public OrderServiceTests()
    {
        service = new OrderService(
            new CartRepository(database.Context),
            new OrderRepository(database.Context),
            paymentService,
            activityLogger);
    }

    [Fact]
    public async Task OrderService_ConfirmPaid_IsIdempotent()
    {
        User seller = database.AddUser("seller@test.ro", UserRole.Seller);
        User buyer = database.AddUser("buyer@test.ro", UserRole.Buyer);
        Material material = database.AddMaterial(seller, "Linear algebra notes", MaterialStatus.Approved);
        database.AddOrder(buyer, material, OrderStatus.Pending, "cs_test_123");
        paymentService.SessionIsPaid = true;

        string firstStatus = await service.ConfirmFromReturnAsync(buyer.Id, "cs_test_123");
        DateTime? firstPaidAt = database.Context.Orders.Single().PaidAt;

        string secondStatus = await service.ConfirmFromReturnAsync(buyer.Id, "cs_test_123");
        DateTime? secondPaidAt = database.Context.Orders.Single().PaidAt;

        Assert.Equal("Paid", firstStatus);
        Assert.Equal("Paid", secondStatus);
        Assert.Equal(firstPaidAt, secondPaidAt);
        Assert.Equal(1, paymentService.PaidChecks);
        Assert.Equal(1, activityLogger.Count(ActivityAction.OrderPaid));
    }

    public void Dispose()
    {
        database.Dispose();
    }
}
