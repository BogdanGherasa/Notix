namespace Notix.Api.Exceptions.Common;

public class FileRejectedException : NotixException
{
    private static readonly int[] AllowedStatusCodes =
    [
        StatusCodes.Status400BadRequest,
        StatusCodes.Status413PayloadTooLarge,
        StatusCodes.Status415UnsupportedMediaType
    ];

    public FileRejectedException(int statusCode, string message)
        : base(statusCode, message)
    {
        if (!AllowedStatusCodes.Contains(statusCode))
            throw new ArgumentOutOfRangeException(nameof(statusCode), statusCode, "Use 400, 413 or 415.");
    }
}
