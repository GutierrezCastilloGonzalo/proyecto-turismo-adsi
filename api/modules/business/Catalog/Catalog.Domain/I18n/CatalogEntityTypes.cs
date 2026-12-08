namespace Catalog.Domain.I18n;

/// <summary>
/// EntityTypes traducibles que pertenecen al módulo Catalog. Deben coincidir carácter a carácter
/// con los declarados en TranslatableRegistry (I18n.Domain), que es el SSOT.
/// Viven acá y no en common/I18n a propósito: el registry central sólo referencia literales.
/// </summary>
public static class CatalogEntityTypes
{
    public const string Tour = "Tour";
    public const string Service = "Service";
    public const string Recommendation = "Recommendation";
    public const string Destination = "Destination";
    public const string Tag = "Tag";
    public const string TourCategory = "TourCategory";
    public const string Itinerary = "Itinerary";
    public const string TourImage = "TourImage";
    public const string Currency = "Currency";
}
