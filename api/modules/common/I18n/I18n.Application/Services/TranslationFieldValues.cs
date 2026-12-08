namespace I18n.Application.Services;

/// <summary>Helpers para armar el diccionario de campos del locale admin.</summary>
public static class TranslationFieldValues
{
    /// <summary>Para Tour: name + description.</summary>
    public static IReadOnlyDictionary<string, string?> NameDescription(
        string name,
        string? description
    ) =>
        new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["name"] = name,
            ["description"] = description,
        };

    /// <summary>Para Service, Recommendation y los ejes de variación: sólo name.</summary>
    public static IReadOnlyDictionary<string, string?> NameOnly(string name) =>
        new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase) { ["name"] = name };

    /// <summary>Para Itinerary: title + description.</summary>
    public static IReadOnlyDictionary<string, string?> TitleDescription(
        string title,
        string? description
    ) =>
        new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["title"] = title,
            ["description"] = description,
        };

    /// <summary>
    /// Para TourImage: sólo altText. Recibe nullable a propósito — un alt vacío no crea fila, y si
    /// existía la borra; es el contrato declarado de UpsertAdminLocaleAsync.
    /// </summary>
    public static IReadOnlyDictionary<string, string?> AltText(string? altText) =>
        new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase) { ["altText"] = altText };
}
