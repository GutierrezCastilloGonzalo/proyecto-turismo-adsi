using System.Globalization;

namespace EmailDelivery.Application.EmailDeliveries;

/// <summary>
/// Política única de minimización de datos para previews de correo fuera de la consola operativa.
/// </summary>
public static class EmailDeliveryPreviewSanitizer
{
    public const int MaxPreviewTextElements = 360;

    public static string? MaskRecipient(string? recipient)
    {
        if (string.IsNullOrWhiteSpace(recipient))
            return null;

        var separator = recipient.IndexOf('@');
        if (separator <= 0 || separator == recipient.Length - 1)
            return "***";

        return $"{recipient[0]}***{recipient[separator..]}";
    }

    public static string CreatePreviewText(string plainTextBody)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plainTextBody);

        var normalized = NormalizeWhitespace(plainTextBody);
        var elementIndexes = StringInfo.ParseCombiningCharacters(normalized);
        if (elementIndexes.Length <= MaxPreviewTextElements)
            return normalized;

        return normalized[..elementIndexes[MaxPreviewTextElements - 1]] + "…";
    }

    private static string NormalizeWhitespace(string value)
    {
        var result = new System.Text.StringBuilder(value.Length);
        var previousWasWhitespace = true;
        foreach (var character in value)
        {
            if (char.IsWhiteSpace(character))
            {
                if (!previousWasWhitespace)
                    result.Append(' ');
                previousWasWhitespace = true;
                continue;
            }

            result.Append(character);
            previousWasWhitespace = false;
        }

        return result.ToString().TrimEnd();
    }
}
