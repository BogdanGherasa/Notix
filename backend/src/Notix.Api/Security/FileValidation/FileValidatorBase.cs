using Notix.Api.Exceptions.Common;

namespace Notix.Api.Security.FileValidation;

public abstract class FileValidatorBase : IFileValidator
{
    public const long MaxFileSizeBytes = 12 * 1024 * 1024;

    protected abstract Dictionary<string, byte[]> SignaturesByExtension { get; }

    public async Task<ValidatedFile> ValidateAsync(IFormFile file)
    {
        string fileName = Path.GetFileName(file.FileName);

        if (file.Length == 0)
        {
            throw new FileRejectedException(StatusCodes.Status400BadRequest,
                "The file " + fileName + " is empty.");
        }

        if (file.Length > MaxFileSizeBytes)
        {
            throw new FileRejectedException(StatusCodes.Status413PayloadTooLarge,
                "The file " + fileName + " exceeds the 12 MB limit.");
        }

        string extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!SignaturesByExtension.ContainsKey(extension))
        {
            string allowed = string.Join(", ", SignaturesByExtension.Keys);
            throw new FileRejectedException(StatusCodes.Status415UnsupportedMediaType,
                "The file " + fileName + " has a type that is not allowed. Allowed: " + allowed + ".");
        }

        byte[] content = await ReadAllBytesAsync(file);

        byte[] expectedSignature = SignaturesByExtension[extension];
        if (!StartsWith(content, expectedSignature))
        {
            throw new FileRejectedException(StatusCodes.Status415UnsupportedMediaType,
                "The content of " + fileName + " does not match its extension.");
        }

        return await InspectContentAsync(content, extension, fileName);
    }

    protected abstract Task<ValidatedFile> InspectContentAsync(byte[] content, string extension, string fileName);

    private static async Task<byte[]> ReadAllBytesAsync(IFormFile file)
    {
        using MemoryStream memory = new MemoryStream();
        await file.CopyToAsync(memory);
        return memory.ToArray();
    }

    private static bool StartsWith(byte[] content, byte[] signature)
    {
        if (content.Length < signature.Length)
        {
            return false;
        }

        for (int i = 0; i < signature.Length; i++)
        {
            if (content[i] != signature[i])
            {
                return false;
            }
        }

        return true;
    }
}
