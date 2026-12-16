namespace Notix.Api.Security.Authorization;

public static class Policies
{
    public const string AnyUser = "AnyUser";
    public const string BuyerOrSeller = "BuyerOrSeller";
    public const string SellerOnly = "SellerOnly";
    public const string AdminOnly = "AdminOnly";
}
