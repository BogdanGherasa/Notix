using Notix.Api.Exceptions.Common;
using Notix.Api.Models.Dtos.Reviews;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Implementations;
using Notix.Api.Services.Implementations;
using Notix.Tests.Fakes;
using Notix.Tests.Helpers;

namespace Notix.Tests;

public class ReviewServiceTests : IDisposable
{
    private readonly TestDatabase database = new TestDatabase();
    private readonly ReviewService service;

    public ReviewServiceTests()
    {
        service = new ReviewService(
            new ReviewRepository(database.Context),
            new MaterialRepository(database.Context),
            new OrderRepository(database.Context),
            new UserRepository(database.Context),
            new FakeActivityLogger());
    }

    [Fact]
    public async Task ReviewService_RejectsReviewWithoutPurchase()
    {
        User seller = database.AddUser("seller@test.ro", UserRole.Seller);
        User buyer = database.AddUser("buyer@test.ro", UserRole.Buyer);
        Material material = database.AddMaterial(seller, "Linear algebra notes", MaterialStatus.Approved);

        CreateReviewRequest request = new CreateReviewRequest { Rating = 5, Comment = "Great notes." };

        await Assert.ThrowsAsync<ForbiddenException>(() => service.CreateAsync(material.Id, buyer.Id, buyer.Email, request));

        Assert.Equal(0, database.Context.Reviews.Count());
    }

    [Fact]
    public async Task ReviewService_RejectsSecondReview()
    {
        User seller = database.AddUser("seller@test.ro", UserRole.Seller);
        User buyer = database.AddUser("buyer@test.ro", UserRole.Buyer);
        Material material = database.AddMaterial(seller, "Linear algebra notes", MaterialStatus.Approved);
        database.AddOrder(buyer, material, OrderStatus.Paid, "cs_test_paid");

        CreateReviewRequest first = new CreateReviewRequest { Rating = 5, Comment = "Great notes." };
        CreateReviewRequest second = new CreateReviewRequest { Rating = 1, Comment = "Changed my mind." };

        await service.CreateAsync(material.Id, buyer.Id, buyer.Email, first);

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(material.Id, buyer.Id, buyer.Email, second));

        Assert.Equal(1, database.Context.Reviews.Count());
    }

    public void Dispose()
    {
        database.Dispose();
    }
}
