namespace Notix.Api.Exceptions.Common;

public class ConflictException(string message)
    : NotixException(StatusCodes.Status409Conflict, message)
{
}
