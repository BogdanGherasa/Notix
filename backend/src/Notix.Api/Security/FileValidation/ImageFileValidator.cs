namespace Notix.Api.Security.FileValidation;

public class ImageFileValidator : FileValidatorBase
{
    private static readonly byte[] JpegSignature = { 0xFF, 0xD8, 0xFF };
    private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    protected override Dictionary<string, byte[]> SignaturesByExtension { get; } = new Dictionary<string, byte[]>
    {
        [".jpg"] = JpegSignature,
        [".jpeg"] = JpegSignature,
        [".png"] = PngSignature
    };

    protected override Task<ValidatedFile> InspectContentAsync(byte[] content, string extension, string fileName)
    {
        ValidatedFile result = new ValidatedFile(content, extension, PageCount: null);
        return Task.FromResult(result);
    }
}
