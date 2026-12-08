namespace I18n.Domain.Translatable;

/// <summary>
/// SSOT de entity types y campos traducibles para las landing pages.
/// Todo el texto vive acá, el español incluido: las tablas base no tienen columnas de texto.
/// Los locales usan códigos ISO 639-1 / BCP 47 idénticos a catalog.languages.code.
/// </summary>
public static class TranslatableRegistry
{
    public const string AdminLocale = "es";

    public static readonly IReadOnlyList<string> LandingLocales = ["en"];

    private static readonly TranslatableFieldDefinition Name = new(
        "name",
        "Nombre",
        TranslatableFieldInput.Text
    );

    private static readonly TranslatableFieldDefinition Description = new(
        "description",
        "Descripción",
        TranslatableFieldInput.Textarea
    );

    private static readonly TranslatableFieldDefinition RichDescription = new(
        "description",
        "Descripción",
        TranslatableFieldInput.RichText
    );

    private static readonly IReadOnlyList<TranslatableFieldDefinition> NameOnly = [Name];

    private static readonly IReadOnlyList<TranslatableFieldDefinition> NameDescription =
    [
        Name,
        Description,
    ];

    private static readonly IReadOnlyList<TranslatableFieldDefinition> ItineraryFields =
    [
        new("title", "Título", TranslatableFieldInput.Text),
        RichDescription,
    ];

    private static readonly IReadOnlyList<TranslatableFieldDefinition> TourImageFields =
    [
        new("altText", "Texto alternativo", TranslatableFieldInput.Text),
    ];

    private static readonly IReadOnlyList<TranslatableEntityDefinition> AllInternal =
    [
        Config("Tour", "Tour"),
        Config("Service", "Servicio", NameOnly),
        Config("Itinerary", "Itinerario", ItineraryFields),
        Config("TourImage", "Imagen de tour", TourImageFields),
        Config("Recommendation", "Recomendación", NameOnly),
        Config("TourCategory", "Categoría de tour", NameOnly),
        Config("Destination", "Destino", NameOnly),
        Config("Tag", "Etiqueta", NameOnly),
        Config("Currency", "Moneda", NameOnly),
        // Los ejes de variación y sus valores solo guardan un código estable en pricing; el nombre
        // que ve el asesor (y el turista en la landing) vive acá, como el resto de catálogos.
        Config("VariantAttribute", "Eje de variación", NameOnly),
        Config("VariantAttributeValue", "Valor de eje de variación", NameOnly),
    ];

    private static readonly Dictionary<string, TranslatableEntityDefinition> ByType =
        AllInternal.ToDictionary(e => e.EntityType, StringComparer.Ordinal);

    public static IReadOnlyList<TranslatableEntityDefinition> All => AllInternal;

    public static bool IsTranslatable(string entityType) =>
        !string.IsNullOrWhiteSpace(entityType) && ByType.ContainsKey(entityType.Trim());

    public static TranslatableEntityDefinition? Get(string entityType)
    {
        if (string.IsNullOrWhiteSpace(entityType))
            return null;
        return ByType.TryGetValue(entityType.Trim(), out var def) ? def : null;
    }

    public static TranslatableEntityDefinition Require(string entityType) =>
        Get(entityType)
        ?? throw new InvalidOperationException($"Entidad no traducible: {entityType}");

    public static bool IsAllowedField(string entityType, string field)
    {
        var def = Get(entityType);
        if (def is null || string.IsNullOrWhiteSpace(field))
            return false;
        return def.Fields.Any(f =>
            string.Equals(f.Field, field.Trim(), StringComparison.OrdinalIgnoreCase)
        );
    }

    public static bool IsLandingLocale(string locale) =>
        !string.IsNullOrWhiteSpace(locale)
        && LandingLocales.Any(l =>
            string.Equals(l, locale.Trim(), StringComparison.OrdinalIgnoreCase)
        );

    /// <summary>
    /// Resuelve un locale entrante contra los declarados, sin distinguir mayúsculas, y devuelve la
    /// forma canónica ("EN" → "en", "pt-br" → "pt-BR"). Null si el locale no está permitido.
    /// </summary>
    public static string? CanonicalLocale(string? locale)
    {
        if (string.IsNullOrWhiteSpace(locale))
            return null;

        var trimmed = locale.Trim();
        if (string.Equals(AdminLocale, trimmed, StringComparison.OrdinalIgnoreCase))
            return AdminLocale;

        return LandingLocales.FirstOrDefault(l =>
            string.Equals(l, trimmed, StringComparison.OrdinalIgnoreCase)
        );
    }

    /// <summary>Devuelve la forma canónica de un campo declarado, o null si no pertenece al tipo.</summary>
    public static string? CanonicalField(string entityType, string field)
    {
        var def = Get(entityType);
        if (def is null || string.IsNullOrWhiteSpace(field))
            return null;

        return def
            .Fields.FirstOrDefault(f =>
                string.Equals(f.Field, field.Trim(), StringComparison.OrdinalIgnoreCase)
            )
            ?.Field;
    }

    private static TranslatableEntityDefinition Config(
        string entityType,
        string label,
        IReadOnlyList<TranslatableFieldDefinition>? fields = null
    ) => new(entityType, label, fields ?? NameDescription, LandingLocales);
}
