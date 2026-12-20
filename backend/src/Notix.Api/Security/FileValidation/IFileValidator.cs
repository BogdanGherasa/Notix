namespace Notix.Api.Security.FileValidation;

public interface IFileValidator
{
    Task<ValidatedFile> ValidateAsync(IFormFile file);
}
