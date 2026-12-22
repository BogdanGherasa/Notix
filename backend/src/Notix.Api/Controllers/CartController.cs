using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notix.Api.Models.Dtos.Cart;
using Notix.Api.Security.Authorization;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Controllers;

[ApiController]
[Route("api/cart")]
[Authorize(Policy = Policies.BuyerOrSeller)]
public class CartController : ControllerBase
{
    private readonly ICartService cartService;

    public CartController(ICartService cartService)
    {
        this.cartService = cartService;
    }

    [HttpGet]
    public async Task<IActionResult> GetCart()
    {
        int userId = HttpContext.User.GetUserId();
        CartResponse cart = await cartService.GetCartAsync(userId);
        return Ok(cart);
    }

    [HttpPost("{materialId:int}")]
    public async Task<IActionResult> Add(int materialId)
    {
        int userId = HttpContext.User.GetUserId();
        CartResponse cart = await cartService.AddAsync(userId, materialId);
        return Ok(cart);
    }

    [HttpDelete("{materialId:int}")]
    public async Task<IActionResult> Remove(int materialId)
    {
        int userId = HttpContext.User.GetUserId();
        CartResponse cart = await cartService.RemoveAsync(userId, materialId);
        return Ok(cart);
    }
}
