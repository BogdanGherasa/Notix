namespace Notix.Api.Exceptions.Common;

public class ForbiddenException(string message = "You do not have permission to perform this action.")
    : NotixException(StatusCodes.Status403Forbidden, message)
{
}
