using Notix.Api.Models.Dtos.Cart;

namespace Notix.Api.Services.Interfaces;

public interface ICartService
{
    Task<CartResponse> GetCartAsync(int userId);

    Task<CartResponse> AddAsync(int userId, int materialId);

    Task<CartResponse> RemoveAsync(int userId, int materialId);
}
