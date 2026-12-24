using Notix.Api.Exceptions.Common;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Implementations;
using Notix.Api.Services.Implementations;
using Notix.Tests.Helpers;

namespace Notix.Tests;

public class CartServiceTests : IDisposable
{
    private readonly TestDatabase database = new TestDatabase();
    private readonly CartService service;

    public CartServiceTests()
    {
        service = new CartService(
            new CartRepository(database.Context),
            new MaterialRepository(database.Context),
            new OrderRepository(database.Context));
    }

    [Fact]
    public async Task CartService_CannotAddOwnMaterial()
    {
        User seller = database.AddUser("seller@test.ro", UserRole.Seller);
        Material material = database.AddMaterial(seller, "Linear algebra notes", MaterialStatus.Approved);

        await Assert.ThrowsAsync<ValidationException>(() => service.AddAsync(seller.Id, material.Id));

        Assert.Equal(0, database.Context.CartItems.Count());
    }

    [Fact]
    public async Task CartService_CannotAddAlreadyPurchasedMaterial()
    {
        User seller = database.AddUser("seller@test.ro", UserRole.Seller);
        User buyer = database.AddUser("buyer@test.ro", UserRole.Buyer);
        Material material = database.AddMaterial(seller, "Linear algebra notes", MaterialStatus.Approved);
        database.AddOrder(buyer, material, OrderStatus.Paid, "cs_test_paid");

        await Assert.ThrowsAsync<ConflictException>(() => service.AddAsync(buyer.Id, material.Id));

        Assert.Equal(0, database.Context.CartItems.Count());
    }

    public void Dispose()
    {
        database.Dispose();
    }
}
