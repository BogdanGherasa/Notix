using Notix.Api.Exceptions.Common;
using Notix.Api.Logging;
using Notix.Api.Models.Dtos.Library;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Interfaces;
using Notix.Api.Services.Common;
using Notix.Api.Services.Interfaces;
using Notix.Api.Storage;

namespace Notix.Api.Services.Implementations;

public class LibraryService : ILibraryService
{
    private readonly IOrderRepository orderRepository;
    private readonly IReviewRepository reviewRepository;
    private readonly IMaterialRepository materialRepository;
    private readonly IFileStorage fileStorage;
    private readonly IActivityLogger activityLogger;

    public LibraryService(
        IOrderRepository orderRepository,
        IReviewRepository reviewRepository,
        IMaterialRepository materialRepository,
        IFileStorage fileStorage,
        IActivityLogger activityLogger)
    {
        this.orderRepository = orderRepository;
        this.reviewRepository = reviewRepository;
        this.materialRepository = materialRepository;
        this.fileStorage = fileStorage;
        this.activityLogger = activityLogger;
    }

    public async Task<List<LibraryItemResponse>> GetLibraryAsync(int buyerId)
    {
        List<OrderItem> paidItems = await orderRepository.GetPaidItemsAsync(buyerId);
        List<int> reviewedMaterialIds = await reviewRepository.GetReviewedMaterialIdsAsync(buyerId);

        List<LibraryItemResponse> library = new List<LibraryItemResponse>();
        List<int> addedMaterialIds = new List<int>();

        foreach (OrderItem item in paidItems)
        {
            if (addedMaterialIds.Contains(item.MaterialId))
            {
                continue;
            }

            addedMaterialIds.Add(item.MaterialId);

            bool canReview = !reviewedMaterialIds.Contains(item.MaterialId);
            library.Add(LibraryItemResponse.FromOrderItem(item, canReview));
        }

        return library;
    }

    public async Task<DownloadFile> GetDownloadAsync(int materialId, int userId, UserRole? role, string? email)
    {
        Material? material = await materialRepository.GetByIdAsync(materialId);
        if (material == null)
        {
            throw new NotFoundException("Material not found.");
        }

        bool isAdmin = role == UserRole.Admin;
        bool isAuthor = material.SellerId == userId;

        bool hasBought = false;
        if (!isAdmin && !isAuthor)
        {
            hasBought = await orderRepository.HasPurchasedAsync(userId, materialId);
        }

        if (!isAdmin && !isAuthor && !hasBought)
        {
            throw new ForbiddenException("You have not bought this material.");
        }

        if (!fileStorage.Exists(StorageFolder.Pdf, material.PdfFileName))
        {
            throw new NotFoundException("The file was not found.");
        }

        activityLogger.Log(ActivityAction.Download, userId, email, "Material " + material.Id);

        string downloadName = SlugHelper.Create(material.Title, "material") + ".pdf";
        return new DownloadFile(material.PdfFileName, downloadName);
    }
}
