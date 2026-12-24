using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Controllers;

[ApiController]
[Route("api/stripe/webhook")]
[AllowAnonymous]
[IgnoreAntiforgeryToken]
public class StripeWebhookController : ControllerBase
{
    private readonly IOrderService orderService;

    public StripeWebhookController(IOrderService orderService)
    {
        this.orderService = orderService;
    }

    [HttpPost]
    public async Task<IActionResult> Receive()
    {
        string json;
        using (StreamReader reader = new StreamReader(HttpContext.Request.Body))
        {
            json = await reader.ReadToEndAsync();
        }

        string signature = HttpContext.Request.Headers["Stripe-Signature"].ToString();

        await orderService.HandleWebhookAsync(json, signature);

        return Ok();
    }
}
