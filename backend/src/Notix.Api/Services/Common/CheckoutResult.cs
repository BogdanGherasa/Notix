namespace Notix.Api.Services.Common;

public sealed record CheckoutResult(
    bool CartChanged,
    string? Url,
    Dictionary<string, string> RemovedMaterials);
