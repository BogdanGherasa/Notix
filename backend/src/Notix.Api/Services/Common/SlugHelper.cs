using System.Globalization;
using System.Text;

namespace Notix.Api.Services.Common;

public static class SlugHelper
{
    private const int MaxLength = 80;

    public static string Create(string text, string fallback)
    {
        string decomposed = text.Normalize(NormalizationForm.FormD);
        StringBuilder builder = new StringBuilder();
        bool lastWasDash = false;

        foreach (char character in decomposed)
        {
            UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            char lower = char.ToLowerInvariant(character);
            bool isLetter = lower >= 'a' && lower <= 'z';
            bool isDigit = lower >= '0' && lower <= '9';

            if (isLetter || isDigit)
            {
                builder.Append(lower);
                lastWasDash = false;
            }
            else if (!lastWasDash && builder.Length > 0)
            {
                builder.Append('-');
                lastWasDash = true;
            }
        }

        string slug = builder.ToString().Trim('-');
        if (slug.Length > MaxLength)
        {
            slug = slug.Substring(0, MaxLength).Trim('-');
        }

        if (slug.Length == 0)
        {
            return fallback;
        }

        return slug;
    }
}
