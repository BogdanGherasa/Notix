using Notix.Api.Exceptions.Common;
using Notix.Api.Models.Dtos.Seller;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Implementations;
using Notix.Api.Security.FileValidation;
using Notix.Api.Services.Implementations;
using Notix.Tests.Fakes;
using Notix.Tests.Helpers;

namespace Notix.Tests;

public class MaterialServiceTests : IDisposable
{
    private readonly TestDatabase database = new TestDatabase();
    private readonly FakeFileStorage fileStorage = new FakeFileStorage();
    private readonly MaterialService service;

    public MaterialServiceTests()
    {
        service = new MaterialService(
            new MaterialRepository(database.Context),
            new LookupRepository(database.Context),
            new PdfFileValidator(),
            new ImageFileValidator(),
            fileStorage,
            new FakeActivityLogger());
    }

    [Theory]
    [InlineData("1,99")]
    [InlineData("500,01")]
    public async Task MaterialService_RejectsPriceOutsideRange(string price)
    {
        User seller = database.AddUser("seller@test.ro", UserRole.Seller);
        Subject subject = database.AddSubject();
        Category category = database.AddCategory();

        MaterialFormRequest request = CreateRequest(subject.Id, category.Id, price);
        request.Pdf = TestFiles.ToFormFile(TestFiles.CreatePdf(1, withJavaScript: false), "notes.pdf");
        request.Cover = TestFiles.ToFormFile(TestFiles.CreateJpeg(400, 600), "cover.jpg");

        ValidationException error = await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(seller.Id, seller.Email, request));

        Assert.True(error.Errors.ContainsKey("price"));
        Assert.Equal(0, database.Context.Materials.Count());
        Assert.Equal(0, fileStorage.FileCount);
    }

    [Fact]
    public async Task MaterialService_ReplacingPdf_ResetsStatusToPending()
    {
        User seller = database.AddUser("seller@test.ro", UserRole.Seller);
        Material material = database.AddMaterial(seller, "Linear algebra notes", MaterialStatus.Approved);

        MaterialFormRequest request = CreateRequest(material.SubjectId, material.CategoryId, "24.99");
        request.Pdf = TestFiles.ToFormFile(TestFiles.CreatePdf(5, withJavaScript: false), "new-version.pdf");

        await service.UpdateAsync(seller.Id, seller.Email, material.Id, request);

        Material updated = database.Context.Materials.Single();
        Assert.Equal(MaterialStatus.Pending, updated.Status);
        Assert.Equal(5, updated.PageCount);
    }

    private static MaterialFormRequest CreateRequest(int subjectId, int categoryId, string price)
    {
        return new MaterialFormRequest
        {
            Title = "Linear algebra notes",
            Description = "Complete notes for the whole semester, with solved examples.",
            SubjectId = subjectId,
            CategoryId = categoryId,
            Price = price
        };
    }

    public void Dispose()
    {
        database.Dispose();
    }
}
