using Notix.Api.Models.Entities;

namespace Notix.Api.Models.Dtos.Cart;

public sealed record CartItemResponse(
    int MaterialId,
    string Title,
    int Price,
    string CategoryName,
    string SubjectName,
    string UniversityName,
    string CoverUrl,
    DateTime AddedAt)
{
    public static CartItemResponse FromCartItem(CartItem cartItem)
    {
        Material material = cartItem.Material;

        return new CartItemResponse(
            MaterialId: material.Id,
            Title: material.Title,
            Price: material.Price,
            CategoryName: material.Category.Name,
            SubjectName: material.Subject.Name,
            UniversityName: material.Subject.Faculty.University.Name,
            CoverUrl: "/api/materials/" + material.Id + "/cover",
            AddedAt: cartItem.AddedAt);
    }
}

public sealed record CartResponse(
    List<CartItemResponse> Items,
    int Count,
    int Total)
{
    public static CartResponse FromCartItems(List<CartItem> cartItems)
    {
        List<CartItemResponse> items = new List<CartItemResponse>();
        int total = 0;

        foreach (CartItem cartItem in cartItems)
        {
            items.Add(CartItemResponse.FromCartItem(cartItem));
            total = total + cartItem.Material.Price;
        }

        return new CartResponse(items, items.Count, total);
    }
}
