using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notix.Api.Exceptions.Common;
using Notix.Api.Models.Dtos.Catalog;
using Notix.Api.Models.Dtos.Reviews;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Common;
using Notix.Api.Security.Authorization;
using Notix.Api.Services.Common;
using Notix.Api.Services.Interfaces;
using Notix.Api.Storage;

namespace Notix.Api.Controllers;

[ApiController]
[Route("api/materials")]
public class MaterialsController : ControllerBase
{
    private readonly ICatalogService catalogService;
    private readonly ILibraryService libraryService;
    private readonly IReviewService reviewService;
    private readonly IFileStorage fileStorage;

    public MaterialsController(
        ICatalogService catalogService,
        ILibraryService libraryService,
        IReviewService reviewService,
        IFileStorage fileStorage)
    {
        this.catalogService = catalogService;
        this.libraryService = libraryService;
        this.reviewService = reviewService;
        this.fileStorage = fileStorage;
    }

    [HttpGet]
    public async Task<IActionResult> GetCatalog([FromQuery] CatalogQueryRequest request)
    {
        PagedResult<MaterialCardResponse> result = await catalogService.GetCatalogAsync(request);
        return Ok(result);
    }

    [HttpGet("featured")]
    public async Task<IActionResult> GetFeatured()
    {
        List<MaterialCardResponse> materials = await catalogService.GetFeaturedAsync();
        return Ok(materials);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetDetails(int id)
    {
        MaterialDetailsResponse details = await catalogService.GetDetailsAsync(
            id, HttpContext.User.GetUserIdOrNull(), HttpContext.User.GetRoleOrNull());
        return Ok(details);
    }

    [HttpGet("{id:int}/similar")]
    public async Task<IActionResult> GetSimilar(int id)
    {
        List<MaterialCardResponse> materials = await catalogService.GetSimilarAsync(
            id, HttpContext.User.GetUserIdOrNull(), HttpContext.User.GetRoleOrNull());
        return Ok(materials);
    }

    [HttpGet("{id:int}/reviews")]
    public async Task<IActionResult> GetReviews(int id)
    {
        List<ReviewResponse> reviews = await catalogService.GetReviewsAsync(
            id, HttpContext.User.GetUserIdOrNull(), HttpContext.User.GetRoleOrNull());
        return Ok(reviews);
    }

    [HttpGet("{id:int}/cover")]
    public async Task<IActionResult> GetCover(int id)
    {
        string fileName = await catalogService.GetCoverFileNameAsync(
            id, HttpContext.User.GetUserIdOrNull(), HttpContext.User.GetRoleOrNull());
        return ImageFile(fileName);
    }

    [HttpGet("{id:int}/previews/{sortOrder:int}")]
    public async Task<IActionResult> GetPreview(int id, int sortOrder)
    {
        string fileName = await catalogService.GetPreviewFileNameAsync(
            id, sortOrder, HttpContext.User.GetUserIdOrNull(), HttpContext.User.GetRoleOrNull());
        return ImageFile(fileName);
    }

    [HttpPost("{id:int}/reviews")]
    [Authorize(Policy = Policies.BuyerOrSeller)]
    public async Task<IActionResult> CreateReview(int id, CreateReviewRequest request)
    {
        int buyerId = HttpContext.User.GetUserId();
        string? buyerEmail = HttpContext.User.FindFirstValue(ClaimTypes.Email);

        ReviewResponse review = await reviewService.CreateAsync(id, buyerId, buyerEmail, request);
        return Created("/api/materials/" + id + "/reviews", review);
    }

    [HttpGet("{id:int}/download")]
    [Authorize(Policy = Policies.AnyUser)]
    public async Task<IActionResult> Download(int id)
    {
        int userId = HttpContext.User.GetUserId();
        UserRole? role = HttpContext.User.GetRoleOrNull();
        string? email = HttpContext.User.FindFirstValue(ClaimTypes.Email);

        DownloadFile download = await libraryService.GetDownloadAsync(id, userId, role, email);

        Stream stream = fileStorage.OpenRead(StorageFolder.Pdf, download.StoredFileName);
        return File(stream, "application/pdf", download.DownloadName);
    }

    private IActionResult ImageFile(string fileName)
    {
        if (!fileStorage.Exists(StorageFolder.Images, fileName))
        {
            throw new NotFoundException("Image not found.");
        }

        Stream stream = fileStorage.OpenRead(StorageFolder.Images, fileName);
        return File(stream, "image/jpeg");
    }
}
