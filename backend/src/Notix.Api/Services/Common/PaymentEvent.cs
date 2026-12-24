namespace Notix.Api.Services.Common;

public sealed record PaymentEvent(PaymentEventType Type, string? SessionId);
