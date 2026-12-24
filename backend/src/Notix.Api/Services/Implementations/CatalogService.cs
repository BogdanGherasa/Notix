using Notix.Api.Exceptions.Common;
using Notix.Api.Models.Dtos.Catalog;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Common;
using Notix.Api.Repositories.Interfaces;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Services.Implementations;

public class CatalogService : ICatalogService
{
    private const int MaxSearchLength = 100;
    private const decimal MaxPriceFilter = 10000;

    private readonly IMaterialRepository materialRepository;
    private readonly IReviewRepository reviewRepository;
    private readonly IOrderRepository orderRepository;
    private readonly ICartRepository cartRepository;

    public CatalogService(
        IMaterialRepository materialRepository,
        IReviewRepository reviewRepository,
        IOrderRepository orderRepository,
        ICartRepository cartRepository)
    {
        this.materialRepository = materialRepository;
        this.reviewRepository = reviewRepository;
        this.orderRepository = orderRepository;
        this.cartRepository = cartRepository;
    }

    public async Task<PagedResult<MaterialCardResponse>> GetCatalogAsync(CatalogQueryRequest request)
    {
        MaterialCatalogQuery query = new MaterialCatalogQuery
        {
            Search = CleanSearch(request.Search),
            UniversityId = request.UniversityId,
            FacultyId = request.FacultyId,
            CategoryId = request.CategoryId,
            MinPrice = ConvertToStoredPrice(request.MinPrice),
            MaxPrice = ConvertToStoredPrice(request.MaxPrice),
            Sort = ParseSort(request.Sort),
            Page = request.Page
        };

        PagedResult<Material> page = await materialRepository.GetCatalogAsync(query);

        List<MaterialCardResponse> items = page.Items.Select(MaterialCardResponse.FromMaterial).ToList();
        return new PagedResult<MaterialCardResponse>(items, page.Total, page.Page, page.PageSize);
    }

    public async Task<List<MaterialCardResponse>> GetFeaturedAsync()
    {
        List<Material> materials = await materialRepository.GetFeaturedAsync();
        return materials.Select(MaterialCardResponse.FromMaterial).ToList();
    }

    public async Task<MaterialDetailsResponse> GetDetailsAsync(int materialId, int? userId, UserRole? role)
    {
        Material material = await GetVisibleMaterialAsync(materialId, userId, role);
        RatingSummary rating = await reviewRepository.GetRatingSummaryAsync(materialId);
        ViewerInfo viewer = await GetViewerInfoAsync(material, userId, role);

        return MaterialDetailsResponse.FromMaterial(material, rating, viewer);
    }

    public async Task<List<MaterialCardResponse>> GetSimilarAsync(int materialId, int? userId, UserRole? role)
    {
        Material material = await GetVisibleMaterialAsync(materialId, userId, role);
        List<Material> similar = await materialRepository.GetSimilarAsync(material);

        return similar.Select(MaterialCardResponse.FromMaterial).ToList();
    }

    public async Task<List<ReviewResponse>> GetReviewsAsync(int materialId, int? userId, UserRole? role)
    {
        await GetVisibleMaterialAsync(materialId, userId, role);
        List<Review> reviews = await reviewRepository.GetForMaterialAsync(materialId);

        return reviews.Select(ReviewResponse.FromReview).ToList();
    }

    public async Task<string> GetCoverFileNameAsync(int materialId, int? userId, UserRole? role)
    {
        Material material = await GetVisibleMaterialAsync(materialId, userId, role);
        return material.CoverFileName;
    }

    public async Task<string> GetPreviewFileNameAsync(int materialId, int sortOrder, int? userId, UserRole? role)
    {
        Material material = await GetVisibleMaterialAsync(materialId, userId, role);

        foreach (MaterialPreview preview in material.Previews)
        {
            if (preview.SortOrder == sortOrder)
            {
                return preview.FileName;
            }
        }

        throw new NotFoundException("Preview not found.");
    }

    private async Task<Material> GetVisibleMaterialAsync(int materialId, int? userId, UserRole? role)
    {
        Material? material = await materialRepository.GetDetailsAsync(materialId);
        if (material == null)
        {
            throw new NotFoundException("Material not found.");
        }

        bool isPublic = IsPublic(material);
        bool isAuthor = userId != null && material.SellerId == userId.Value;
        bool isAdmin = role == UserRole.Admin;

        if (!isPublic && !isAuthor && !isAdmin)
        {
            bool hasBought = false;
            if (userId != null)
            {
                hasBought = await orderRepository.HasPurchasedAsync(userId.Value, material.Id);
            }

            if (!hasBought)
            {
                throw new NotFoundException("Material not found.");
            }
        }

        return material;
    }

    private async Task<ViewerInfo> GetViewerInfoAsync(Material material, int? userId, UserRole? role)
    {
        if (userId == null)
        {
            return new ViewerInfo(IsAuthor: false, Owned: false, InCart: false, CanBuy: false, CanReview: false);
        }

        int currentUserId = userId.Value;

        bool isAuthor = material.SellerId == currentUserId;
        bool owned = await orderRepository.HasPurchasedAsync(currentUserId, material.Id);
        bool inCart = await cartRepository.ContainsAsync(currentUserId, material.Id);

        bool canPurchase = role == UserRole.Buyer || role == UserRole.Seller;
        bool canBuy = canPurchase && IsPublic(material) && !isAuthor && !owned && !inCart;

        bool canReview = false;
        if (owned)
        {
            bool alreadyReviewed = await reviewRepository.ExistsAsync(material.Id, currentUserId);
            canReview = !alreadyReviewed;
        }

        return new ViewerInfo(isAuthor, owned, inCart, canBuy, canReview);
    }

    private static bool IsPublic(Material material)
    {
        return material.Status == MaterialStatus.Approved && !material.IsDeleted;
    }

    private static string? CleanSearch(string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return null;
        }

        string trimmed = search.Trim();
        if (trimmed.Length > MaxSearchLength)
        {
            trimmed = trimmed.Substring(0, MaxSearchLength);
        }

        return trimmed;
    }

    private static int? ConvertToStoredPrice(decimal? price)
    {
        if (price == null)
        {
            return null;
        }

        decimal clamped = Math.Clamp(price.Value, 0, MaxPriceFilter);
        return (int)Math.Round(clamped * 100);
    }

    private static MaterialSort ParseSort(string? sort)
    {
        if (sort == "price_asc")
        {
            return MaterialSort.PriceAsc;
        }

        if (sort == "price_desc")
        {
            return MaterialSort.PriceDesc;
        }

        if (sort == "title")
        {
            return MaterialSort.Title;
        }

        return MaterialSort.Newest;
    }
}
