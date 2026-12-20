namespace Notix.Api.Security.FileValidation;

public sealed record ValidatedFile(byte[] Content, string Extension, int? PageCount);
