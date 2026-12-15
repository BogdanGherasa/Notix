namespace Notix.Api.Exceptions.Common;

public class PaymentException(string message = "The payment could not be processed.", Exception? innerException = null)
    : NotixException(StatusCodes.Status502BadGateway, message, innerException)
{
}
