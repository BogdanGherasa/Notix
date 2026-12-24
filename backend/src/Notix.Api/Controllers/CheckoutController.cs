using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notix.Api.Exceptions.Middleware;
using Notix.Api.Models.Dtos.Checkout;
using Notix.Api.Security.Authorization;
using Notix.Api.Services.Common;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Controllers;

[ApiController]
[Route("api/checkout")]
[Authorize(Policy = Policies.BuyerOrSeller)]
public class CheckoutController : ControllerBase
{
    private const string CartChangedMessage = "Some materials are no longer available and were removed from your cart.";

    private readonly IOrderService orderService;

    public CheckoutController(IOrderService orderService)
    {
        this.orderService = orderService;
    }

    [HttpPost]
    public async Task<IActionResult> Checkout()
    {
        int buyerId = HttpContext.User.GetUserId();
        string? buyerEmail = HttpContext.User.FindFirstValue(ClaimTypes.Email);

        CheckoutResult result = await orderService.CheckoutAsync(buyerId, buyerEmail);

        if (result.CartChanged)
        {
            ErrorResponse error = new ErrorResponse(CartChangedMessage, result.RemovedMaterials);
            return Conflict(error);
        }

        CheckoutResponse response = new CheckoutResponse(result.Url!);
        return Ok(response);
    }

    [HttpGet("confirm")]
    public async Task<IActionResult> Confirm([FromQuery(Name = "session_id")] string? sessionId)
    {
        int buyerId = HttpContext.User.GetUserId();

        string status = await orderService.ConfirmFromReturnAsync(buyerId, sessionId);

        ConfirmCheckoutResponse response = new ConfirmCheckoutResponse(status);
        return Ok(response);
    }
}
