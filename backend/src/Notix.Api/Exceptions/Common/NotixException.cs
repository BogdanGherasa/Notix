namespace Notix.Api.Exceptions.Common;

public abstract class NotixException(int statusCode, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public int StatusCode { get; } = statusCode;
}
