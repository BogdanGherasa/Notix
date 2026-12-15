namespace Notix.Api.Exceptions.Middleware;

public record ErrorResponse(string Error, IReadOnlyDictionary<string, string>? Details = null);
