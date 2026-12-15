namespace Notix.Api.Exceptions.Common;

public class ValidationException(
    string message = "The submitted data is not valid.",
    IReadOnlyDictionary<string, string>? errors = null)
    : NotixException(StatusCodes.Status400BadRequest, message)
{
    public IReadOnlyDictionary<string, string> Errors { get; } = errors ?? new Dictionary<string, string>();
}
