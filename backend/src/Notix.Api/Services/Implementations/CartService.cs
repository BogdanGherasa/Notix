using Notix.Api.Exceptions.Common;
using Notix.Api.Models.Dtos.Cart;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Interfaces;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Services.Implementations;

public class CartService : ICartService
{
    private readonly ICartRepository cartRepository;
    private readonly IMaterialRepository materialRepository;
    private readonly IOrderRepository orderRepository;

    public CartService(
        ICartRepository cartRepository,
        IMaterialRepository materialRepository,
        IOrderRepository orderRepository)
    {
        this.cartRepository = cartRepository;
        this.materialRepository = materialRepository;
        this.orderRepository = orderRepository;
    }

    public async Task<CartResponse> GetCartAsync(int userId)
    {
        List<CartItem> cartItems = await cartRepository.GetItemsAsync(userId);
        return CartResponse.FromCartItems(cartItems);
    }

    public async Task<CartResponse> AddAsync(int userId, int materialId)
    {
        Material? material = await materialRepository.GetByIdAsync(materialId);
        if (material == null || material.Status != MaterialStatus.Approved || material.IsDeleted)
        {
            throw new NotFoundException("Material not found.");
        }

        if (material.SellerId == userId)
        {
            throw new ValidationException("You cannot buy your own material.");
        }

        bool alreadyBought = await orderRepository.HasPurchasedAsync(userId, materialId);
        if (alreadyBought)
        {
            throw new ConflictException("You have already bought this material.");
        }

        bool alreadyInCart = await cartRepository.ContainsAsync(userId, materialId);
        if (alreadyInCart)
        {
            throw new ConflictException("This material is already in your cart.");
        }

        CartItem cartItem = new CartItem
        {
            UserId = userId,
            MaterialId = materialId
        };

        await cartRepository.AddAsync(cartItem);
        await cartRepository.SaveChangesAsync();

        return await GetCartAsync(userId);
    }

    public async Task<CartResponse> RemoveAsync(int userId, int materialId)
    {
        CartItem? cartItem = await cartRepository.GetItemAsync(userId, materialId);
        if (cartItem == null)
        {
            throw new NotFoundException("This material is not in your cart.");
        }

        cartRepository.Remove(cartItem);
        await cartRepository.SaveChangesAsync();

        return await GetCartAsync(userId);
    }
}
