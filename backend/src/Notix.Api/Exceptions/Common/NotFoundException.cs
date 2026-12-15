namespace Notix.Api.Exceptions.Common;

public class NotFoundException(string message = "The requested resource was not found.")
    : NotixException(StatusCodes.Status404NotFound, message)
{
}
