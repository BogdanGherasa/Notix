using System.Text;
using Microsoft.AspNetCore.Http;
using Notix.Api.Exceptions.Common;
using Notix.Api.Security.FileValidation;
using Notix.Tests.Helpers;

namespace Notix.Tests;

public class FileValidationTests
{
    private readonly PdfFileValidator pdfValidator = new PdfFileValidator();
    private readonly ImageFileValidator imageValidator = new ImageFileValidator();

    [Fact]
    public async Task PdfValidator_RejectsFileWithoutPdfSignature()
    {
        byte[] content = Encoding.ASCII.GetBytes("MZ this is really an exe renamed to pdf");
        IFormFile file = TestFiles.ToFormFile(content, "notes.pdf");

        FileRejectedException error = await Assert.ThrowsAsync<FileRejectedException>(() => pdfValidator.ValidateAsync(file));

        Assert.Equal(StatusCodes.Status415UnsupportedMediaType, error.StatusCode);
    }

    [Fact]
    public async Task PdfValidator_RejectsPdfContainingJavaScript()
    {
        byte[] content = TestFiles.CreatePdf(1, withJavaScript: true);
        IFormFile file = TestFiles.ToFormFile(content, "notes.pdf");

        FileRejectedException error = await Assert.ThrowsAsync<FileRejectedException>(() => pdfValidator.ValidateAsync(file));

        Assert.Contains("scripts", error.Message);
    }

    [Fact]
    public async Task PdfValidator_RejectsDataAfterEof()
    {
        byte[] cleanPdf = TestFiles.CreatePdf(1, withJavaScript: false);
        byte[] hiddenData = new byte[2000];
        byte[] content = new byte[cleanPdf.Length + hiddenData.Length];
        cleanPdf.CopyTo(content, 0);
        hiddenData.CopyTo(content, cleanPdf.Length);

        IFormFile file = TestFiles.ToFormFile(content, "notes.pdf");

        FileRejectedException error = await Assert.ThrowsAsync<FileRejectedException>(() => pdfValidator.ValidateAsync(file));

        Assert.Contains("hidden data", error.Message);
    }

    [Fact]
    public async Task PdfValidator_AcceptsCleanPdf_AndReturnsPageCount()
    {
        byte[] content = TestFiles.CreatePdf(3, withJavaScript: false);
        IFormFile file = TestFiles.ToFormFile(content, "notes.pdf");

        ValidatedFile result = await pdfValidator.ValidateAsync(file);

        Assert.Equal(3, result.PageCount);
        Assert.Equal(".pdf", result.Extension);
    }

    [Fact]
    public async Task FileValidator_RejectsFileLargerThan12MB()
    {
        byte[] content = new byte[13 * 1024 * 1024];
        Encoding.ASCII.GetBytes("%PDF-").CopyTo(content, 0);
        IFormFile file = TestFiles.ToFormFile(content, "big.pdf");

        FileRejectedException error = await Assert.ThrowsAsync<FileRejectedException>(() => pdfValidator.ValidateAsync(file));

        Assert.Equal(StatusCodes.Status413PayloadTooLarge, error.StatusCode);
    }

    [Theory]
    [InlineData("virus.exe")]
    [InlineData("shell.php")]
    [InlineData("notes.pdf.exe")]
    [InlineData("drawing.svg")]
    [InlineData("noextension")]
    public async Task FileValidator_RejectsDisallowedExtensions(string fileName)
    {
        byte[] content = TestFiles.CreatePdf(1, withJavaScript: false);
        IFormFile file = TestFiles.ToFormFile(content, fileName);

        FileRejectedException error = await Assert.ThrowsAsync<FileRejectedException>(() => pdfValidator.ValidateAsync(file));

        Assert.Equal(StatusCodes.Status415UnsupportedMediaType, error.StatusCode);
    }

    [Fact]
    public async Task ImageValidator_StripsExifAndOutputsJpeg()
    {
        byte[] content = TestFiles.CreateJpegWithExif("GPS 45.6427 25.5887");
        Assert.True(TestFiles.ContainsSequence(content, Encoding.ASCII.GetBytes("Exif\0\0")));

        IFormFile file = TestFiles.ToFormFile(content, "cover.jpg");

        ValidatedFile result = await imageValidator.ValidateAsync(file);

        byte[] jpegStart = { 0xFF, 0xD8, 0xFF };
        byte[] exifSegment = Encoding.ASCII.GetBytes("Exif\0\0");
        byte[] hiddenText = Encoding.ASCII.GetBytes("GPS 45.6427");

        Assert.True(TestFiles.ContainsSequence(result.Content[..3], jpegStart));
        Assert.False(TestFiles.ContainsSequence(result.Content, exifSegment));
        Assert.False(TestFiles.ContainsSequence(result.Content, hiddenText));
        Assert.Equal(".jpg", result.Extension);
    }
}
