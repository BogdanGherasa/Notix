namespace Notix.Api.Security.FileValidation;

public class PdfFileValidator : FileValidatorBase
{
    private static readonly byte[] PdfSignature = { 0x25, 0x50, 0x44, 0x46, 0x2D };

    protected override Dictionary<string, byte[]> SignaturesByExtension { get; } = new Dictionary<string, byte[]>
    {
        [".pdf"] = PdfSignature
    };

    protected override Task<ValidatedFile> InspectContentAsync(byte[] content, string extension, string fileName)
    {
        ValidatedFile result = new ValidatedFile(content, extension, PageCount: null);
        return Task.FromResult(result);
    }
}
