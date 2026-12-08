namespace Catalog.Application.Tours;

/// <summary>
/// Claves de las secciones copiables de un tour. Son el contrato con el admin; cambiarlas rompe el
/// diálogo del frontend, así que viven acá como únicos literales.
/// </summary>
public static class DuplicateTourSections
{
    public const string Details = "details";
    public const string Itinerary = "itinerary";
    public const string Classification = "classification";
    public const string Services = "services";
    public const string Recommendations = "recommendations";
    public const string Images = "images";
    public const string Pricing = "pricing";

    public static readonly IReadOnlyList<string> All =
    [
        Details,
        Itinerary,
        Classification,
        Services,
        Recommendations,
        Images,
        Pricing,
    ];

    public static bool IsKnown(string section) =>
        All.Any(s => string.Equals(s, section, StringComparison.OrdinalIgnoreCase));
}
