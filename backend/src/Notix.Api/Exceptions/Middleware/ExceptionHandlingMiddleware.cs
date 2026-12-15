using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Notix.Api.Exceptions.Common;
using Stripe;

namespace Notix.Api.Exceptions.Middleware;

public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public const string ConflictMessage = "The data conflicts with existing information.";
    public const string PaymentMessage = "The payment could not be processed.";
    public const string UnexpectedMessage = "An unexpected error occurred.";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
            {
                logger.LogError(exception, "Unhandled exception after the response started for {Method} {Path}.",
                    context.Request.Method, context.Request.Path);
                throw;
            }

            var (statusCode, body) = Map(exception);
            Log(exception, statusCode, context);

            context.Response.Clear();
            context.Response.StatusCode = statusCode;
            await context.Response.WriteAsJsonAsync(body, JsonOptions);
        }
    }

    private static (int StatusCode, ErrorResponse Body) Map(Exception exception)
    {
        if (exception is ValidationException validation)
        {
            var details = validation.Errors.Count > 0 ? validation.Errors : null;
            return (validation.StatusCode, new ErrorResponse(validation.Message, details));
        }

        if (exception is NotixException notix)
        {
            return (notix.StatusCode, new ErrorResponse(notix.Message));
        }

        if (exception is DbUpdateException)
        {
            return (StatusCodes.Status409Conflict, new ErrorResponse(ConflictMessage));
        }

        if (exception is StripeException)
        {
            return (StatusCodes.Status502BadGateway, new ErrorResponse(PaymentMessage));
        }

        return (StatusCodes.Status500InternalServerError, new ErrorResponse(UnexpectedMessage));
    }

    private void Log(Exception exception, int statusCode, HttpContext context)
    {
        var method = context.Request.Method;
        var path = context.Request.Path;

        if (statusCode >= StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Request {Method} {Path} failed with {StatusCode}.", method, path, statusCode);
        else if (exception is DbUpdateException)
            logger.LogWarning(exception, "Request {Method} {Path} failed with {StatusCode}.", method, path, statusCode);
        else
            logger.LogWarning("Request {Method} {Path} failed with {StatusCode}: {Message}", method, path, statusCode, exception.Message);
    }
}
