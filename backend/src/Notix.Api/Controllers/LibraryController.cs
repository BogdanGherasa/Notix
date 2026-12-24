using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notix.Api.Models.Dtos.Library;
using Notix.Api.Security.Authorization;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Controllers;

[ApiController]
[Route("api/library")]
[Authorize(Policy = Policies.BuyerOrSeller)]
public class LibraryController : ControllerBase
{
    private readonly ILibraryService libraryService;

    public LibraryController(ILibraryService libraryService)
    {
        this.libraryService = libraryService;
    }

    [HttpGet]
    public async Task<IActionResult> GetLibrary()
    {
        int buyerId = HttpContext.User.GetUserId();
        List<LibraryItemResponse> library = await libraryService.GetLibraryAsync(buyerId);
        return Ok(library);
    }
}
