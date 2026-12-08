using Catalog.Domain.Entities;

namespace Catalog.Domain;

/// <summary>
/// Qué unidades comerciales acepta cada tipo de servicio. Matriz estática, sin tabla: ningún
/// caso de uso necesita unidades definibles por operador. `OTHER` acepta todo (fallback para
/// servicios sin tipar).
/// </summary>
public static class BillingRules
{
    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> AllowedByType =
        new Dictionary<string, IReadOnlySet<string>>
        {
            [Service.ServiceTypes.Transport] = new HashSet<string>
            {
                "PER_VEHICLE_TRIP",
                "PER_LOT",
                "PER_PERSON",
            },
            [Service.ServiceTypes.Ticket] = new HashSet<string> { "PER_PERSON", "PER_LOT" },
            [Service.ServiceTypes.Guide] = new HashSet<string> { "PER_LOT", "PER_PERSON" },
            [Service.ServiceTypes.Meal] = new HashSet<string> { "PER_PERSON", "PER_LOT" },
            [Service.ServiceTypes.Lodging] = new HashSet<string>
            {
                "PER_ROOM_NIGHT",
                "PER_NIGHT_FLAT",
                "PER_PERSON",
                "PER_LOT",
            },
            [Service.ServiceTypes.Other] = new HashSet<string>
            {
                "PER_PERSON",
                "PER_LOT",
                "PER_ROOM_NIGHT",
                "PER_NIGHT_FLAT",
                "PER_VEHICLE_TRIP",
                "FREE",
            },
        };

    /// <summary>¿Puede este tipo de servicio costearse con esta unidad?</summary>
    public static bool IsUnitAllowed(string serviceType, string billingUnit)
    {
        if (string.IsNullOrWhiteSpace(serviceType) || string.IsNullOrWhiteSpace(billingUnit))
            return false;
        if (string.Equals(billingUnit.Trim(), "FREE", StringComparison.OrdinalIgnoreCase))
            return true;
        return AllowedByType.TryGetValue(serviceType.Trim(), out var allowed)
            && allowed.Contains(billingUnit.Trim());
    }
}
