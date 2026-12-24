using System.Globalization;

namespace Notix.Api.Services.Common;

public static class PriceParser
{
    public const string ErrorMessage = "The price must be between 2 and 500 RON, with at most 2 decimals.";

    private const decimal MinPrice = 2;
    private const decimal MaxPrice = 500;

    public static bool TryParse(string? text, out int price)
    {
        price = 0;

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string normalized = text.Trim().Replace(',', '.');
        bool isNumber = decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal value);
        if (!isNumber)
        {
            return false;
        }

        if (value < MinPrice || value > MaxPrice || decimal.Round(value, 2) != value)
        {
            return false;
        }

        price = (int)(value * 100);
        return true;
    }
}
