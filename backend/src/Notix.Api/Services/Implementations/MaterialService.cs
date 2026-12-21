using System.Globalization;
using Notix.Api.Exceptions.Common;
using Notix.Api.Logging;
using Notix.Api.Models.Dtos.Seller;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Common;
using Notix.Api.Repositories.Interfaces;
using Notix.Api.Security.FileValidation;
using Notix.Api.Services.Interfaces;
using Notix.Api.Storage;

namespace Notix.Api.Services.Implementations;

public class MaterialService : IMaterialService
{
    private const int MaxPreviews = 4;
    private const int MaxTags = 10;
    private const decimal MinPrice = 2;
    private const decimal MaxPrice = 500;

    private readonly IMaterialRepository materialRepository;
    private readonly ILookupRepository lookupRepository;
    private readonly PdfFileValidator pdfValidator;
    private readonly ImageFileValidator imageValidator;
    private readonly IFileStorage fileStorage;
    private readonly IActivityLogger activityLogger;

    public MaterialService(
        IMaterialRepository materialRepository,
        ILookupRepository lookupRepository,
        PdfFileValidator pdfValidator,
        ImageFileValidator imageValidator,
        IFileStorage fileStorage,
        IActivityLogger activityLogger)
    {
        this.materialRepository = materialRepository;
        this.lookupRepository = lookupRepository;
        this.pdfValidator = pdfValidator;
        this.imageValidator = imageValidator;
        this.fileStorage = fileStorage;
        this.activityLogger = activityLogger;
    }

    public async Task<List<SellerMaterialListItem>> GetMyMaterialsAsync(int sellerId)
    {
        List<SellerMaterialSummary> summaries = await materialRepository.GetSellerMaterialsAsync(sellerId);
        return summaries.Select(SellerMaterialListItem.FromSummary).ToList();
    }

    public async Task<SellerMaterialResponse> GetMyMaterialAsync(int sellerId, int materialId)
    {
        Material material = await GetOwnMaterialAsync(sellerId, materialId);
        return SellerMaterialResponse.FromMaterial(material);
    }

    public async Task<SellerMaterialResponse> CreateAsync(int sellerId, string? sellerEmail, MaterialFormRequest request)
    {
        MaterialFields fields = await ValidateFieldsAsync(request, isNewMaterial: true);

        ValidatedFile pdf = await ValidateFileAsync(pdfValidator, request.Pdf!, sellerId, sellerEmail);
        ValidatedFile cover = await ValidateFileAsync(imageValidator, request.Cover!, sellerId, sellerEmail);
        List<ValidatedFile> previews = await ValidatePreviewsAsync(request.Previews, sellerId, sellerEmail);

        string? savedPdfFileName = null;
        List<string> savedImageFileNames = new List<string>();
        Material material;

        try
        {
            savedPdfFileName = await fileStorage.SaveAsync(pdf.Content, StorageFolder.Pdf, pdf.Extension);
            string coverFileName = await fileStorage.SaveAsync(cover.Content, StorageFolder.Images, cover.Extension);
            savedImageFileNames.Add(coverFileName);

            material = new Material
            {
                SellerId = sellerId,
                SubjectId = fields.SubjectId,
                CategoryId = fields.CategoryId,
                Title = fields.Title,
                Description = fields.Description,
                Price = fields.Price,
                PageCount = pdf.PageCount ?? 0,
                FileSizeBytes = pdf.Content.Length,
                PdfFileName = savedPdfFileName,
                CoverFileName = coverFileName,
                Status = MaterialStatus.Pending
            };

            await AddPreviewsAsync(material, previews, savedImageFileNames);
            await AttachTagsAsync(material, fields.Tags);

            await materialRepository.AddAsync(material);
            await materialRepository.SaveChangesAsync();
        }
        catch
        {
            DeleteSavedFiles(savedPdfFileName, savedImageFileNames);
            throw;
        }

        activityLogger.Log(ActivityAction.MaterialCreated, sellerId, sellerEmail, "Material " + material.Id);

        return await GetMyMaterialAsync(sellerId, material.Id);
    }

    public async Task<SellerMaterialResponse> UpdateAsync(int sellerId, string? sellerEmail, int materialId, MaterialFormRequest request)
    {
        Material material = await GetOwnMaterialAsync(sellerId, materialId);
        if (material.IsDeleted)
        {
            throw new NotFoundException("Material not found.");
        }

        MaterialFields fields = await ValidateFieldsAsync(request, isNewMaterial: false);

        ValidatedFile? pdf = null;
        if (request.Pdf != null)
        {
            pdf = await ValidateFileAsync(pdfValidator, request.Pdf, sellerId, sellerEmail);
        }

        ValidatedFile? cover = null;
        if (request.Cover != null)
        {
            cover = await ValidateFileAsync(imageValidator, request.Cover, sellerId, sellerEmail);
        }

        List<ValidatedFile> previews = await ValidatePreviewsAsync(request.Previews, sellerId, sellerEmail);

        string? savedPdfFileName = null;
        List<string> savedImageFileNames = new List<string>();
        string? oldPdfFileName = null;
        List<string> oldImageFileNames = new List<string>();

        try
        {
            material.Title = fields.Title;
            material.Description = fields.Description;
            material.Price = fields.Price;
            material.SubjectId = fields.SubjectId;
            material.CategoryId = fields.CategoryId;

            if (pdf != null)
            {
                savedPdfFileName = await fileStorage.SaveAsync(pdf.Content, StorageFolder.Pdf, pdf.Extension);
                oldPdfFileName = material.PdfFileName;

                material.PdfFileName = savedPdfFileName;
                material.PageCount = pdf.PageCount ?? 0;
                material.FileSizeBytes = pdf.Content.Length;
            }

            if (cover != null)
            {
                string coverFileName = await fileStorage.SaveAsync(cover.Content, StorageFolder.Images, cover.Extension);
                savedImageFileNames.Add(coverFileName);
                oldImageFileNames.Add(material.CoverFileName);

                material.CoverFileName = coverFileName;
            }

            if (previews.Count > 0)
            {
                List<MaterialPreview> oldPreviews = new List<MaterialPreview>(material.Previews);
                foreach (MaterialPreview oldPreview in oldPreviews)
                {
                    oldImageFileNames.Add(oldPreview.FileName);
                    materialRepository.RemovePreview(oldPreview);
                }

                await AddPreviewsAsync(material, previews, savedImageFileNames);
            }

            await ReplaceTagsAsync(material, fields.Tags);

            if (pdf != null || material.Status == MaterialStatus.Rejected)
            {
                material.Status = MaterialStatus.Pending;
                material.RejectionReason = null;
            }

            await materialRepository.SaveChangesAsync();
        }
        catch
        {
            DeleteSavedFiles(savedPdfFileName, savedImageFileNames);
            throw;
        }

        DeleteSavedFiles(oldPdfFileName, oldImageFileNames);

        activityLogger.Log(ActivityAction.MaterialUpdated, sellerId, sellerEmail, "Material " + material.Id);

        return await GetMyMaterialAsync(sellerId, material.Id);
    }

    public async Task DeleteAsync(int sellerId, string? sellerEmail, int materialId)
    {
        Material material = await GetOwnMaterialAsync(sellerId, materialId);
        if (material.IsDeleted)
        {
            throw new NotFoundException("Material not found.");
        }

        material.IsDeleted = true;
        await materialRepository.SaveChangesAsync();

        activityLogger.Log(ActivityAction.MaterialDeleted, sellerId, sellerEmail, "Material " + material.Id);
    }

    private async Task<Material> GetOwnMaterialAsync(int sellerId, int materialId)
    {
        Material? material = await materialRepository.GetDetailsAsync(materialId);
        if (material == null)
        {
            throw new NotFoundException("Material not found.");
        }

        if (material.SellerId != sellerId)
        {
            throw new ForbiddenException("You can only manage your own materials.");
        }

        return material;
    }

    private async Task<MaterialFields> ValidateFieldsAsync(MaterialFormRequest request, bool isNewMaterial)
    {
        Dictionary<string, string> errors = new Dictionary<string, string>();

        string title = request.Title.Trim();
        if (title.Length < 5 || title.Length > 120)
        {
            errors["title"] = "The title must have 5-120 characters.";
        }

        string description = request.Description.Trim();
        if (description.Length < 20 || description.Length > 3000)
        {
            errors["description"] = "The description must have 20-3000 characters.";
        }

        bool priceIsValid = TryParsePrice(request.Price, out int price);
        if (!priceIsValid)
        {
            errors["price"] = "The price must be between 2 and 500 RON, with at most 2 decimals.";
        }

        Subject? subject = await lookupRepository.GetSubjectAsync(request.SubjectId);
        if (subject == null)
        {
            errors["subjectId"] = "Choose an existing subject.";
        }

        bool categoryExists = await lookupRepository.CategoryExistsAsync(request.CategoryId);
        if (!categoryExists)
        {
            errors["categoryId"] = "Choose an existing category.";
        }

        List<string> tags = ParseTags(request.Tags);
        if (tags.Count > MaxTags || !AllTagsHaveValidLength(tags))
        {
            errors["tags"] = "Use at most 10 tags, each with 2-30 characters.";
        }

        if (isNewMaterial && request.Pdf == null)
        {
            errors["pdf"] = "The PDF file is required.";
        }

        if (isNewMaterial && request.Cover == null)
        {
            errors["cover"] = "The cover image is required.";
        }

        if (request.Previews.Count > MaxPreviews)
        {
            errors["previews"] = "Upload at most 4 preview images.";
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("The submitted data is not valid.", errors);
        }

        return new MaterialFields(title, description, price, request.SubjectId, request.CategoryId, tags);
    }

    private async Task<ValidatedFile> ValidateFileAsync(IFileValidator validator, IFormFile file, int sellerId, string? sellerEmail)
    {
        try
        {
            return await validator.ValidateAsync(file);
        }
        catch (FileRejectedException exception)
        {
            activityLogger.Log(ActivityAction.FileRejected, sellerId, sellerEmail, exception.Message);
            throw;
        }
    }

    private async Task<List<ValidatedFile>> ValidatePreviewsAsync(List<IFormFile> files, int sellerId, string? sellerEmail)
    {
        List<ValidatedFile> previews = new List<ValidatedFile>();
        foreach (IFormFile file in files)
        {
            previews.Add(await ValidateFileAsync(imageValidator, file, sellerId, sellerEmail));
        }

        return previews;
    }

    private async Task AddPreviewsAsync(Material material, List<ValidatedFile> previews, List<string> savedImageFileNames)
    {
        for (int i = 0; i < previews.Count; i++)
        {
            string previewFileName = await fileStorage.SaveAsync(previews[i].Content, StorageFolder.Images, previews[i].Extension);
            savedImageFileNames.Add(previewFileName);
            material.Previews.Add(new MaterialPreview { FileName = previewFileName, SortOrder = i + 1 });
        }
    }

    private async Task ReplaceTagsAsync(Material material, List<string> tagNames)
    {
        List<string> keptTagNames = new List<string>();

        List<MaterialTag> currentTags = new List<MaterialTag>(material.MaterialTags);
        foreach (MaterialTag materialTag in currentTags)
        {
            if (tagNames.Contains(materialTag.Tag.Name))
            {
                keptTagNames.Add(materialTag.Tag.Name);
            }
            else
            {
                materialRepository.RemoveMaterialTag(materialTag);
            }
        }

        List<string> newTagNames = new List<string>();
        foreach (string tagName in tagNames)
        {
            if (!keptTagNames.Contains(tagName))
            {
                newTagNames.Add(tagName);
            }
        }

        await AttachTagsAsync(material, newTagNames);
    }

    private async Task AttachTagsAsync(Material material, List<string> tagNames)
    {
        if (tagNames.Count == 0)
        {
            return;
        }

        List<Tag> existingTags = await materialRepository.GetTagsByNamesAsync(tagNames);

        foreach (string tagName in tagNames)
        {
            Tag? tag = FindTag(existingTags, tagName);
            if (tag == null)
            {
                tag = new Tag { Name = tagName };
            }

            material.MaterialTags.Add(new MaterialTag { Tag = tag });
        }
    }

    private void DeleteSavedFiles(string? pdfFileName, List<string> imageFileNames)
    {
        if (pdfFileName != null)
        {
            fileStorage.Delete(StorageFolder.Pdf, pdfFileName);
        }

        foreach (string imageFileName in imageFileNames)
        {
            fileStorage.Delete(StorageFolder.Images, imageFileName);
        }
    }

    private static bool TryParsePrice(string text, out int price)
    {
        price = 0;

        string normalized = text.Trim().Replace(',', '.');
        bool isNumber = decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal value);
        if (!isNumber)
        {
            return false;
        }

        if (value < MinPrice || value > MaxPrice || decimal.Round(value, 2) != value)
        {
            return false;
        }

        price = (int)(value * 100);
        return true;
    }

    private static List<string> ParseTags(string? tags)
    {
        List<string> result = new List<string>();
        if (string.IsNullOrWhiteSpace(tags))
        {
            return result;
        }

        foreach (string part in tags.Split(','))
        {
            string tag = part.Trim().ToLowerInvariant();
            if (tag.Length > 0 && !result.Contains(tag))
            {
                result.Add(tag);
            }
        }

        return result;
    }

    private static bool AllTagsHaveValidLength(List<string> tags)
    {
        foreach (string tag in tags)
        {
            if (tag.Length < 2 || tag.Length > 30)
            {
                return false;
            }
        }

        return true;
    }

    private static Tag? FindTag(List<Tag> tags, string name)
    {
        foreach (Tag tag in tags)
        {
            if (tag.Name == name)
            {
                return tag;
            }
        }

        return null;
    }

    private sealed record MaterialFields(
        string Title,
        string Description,
        int Price,
        int SubjectId,
        int CategoryId,
        List<string> Tags);
}
