namespace IdentityLookup.Domain.ValueObjects;

/// <summary>
/// Establecimiento anexo devuelto por la API Peru (<c>/api/ruc/establecimientos</c>).
/// Flat — se usa para construir IssuerEstablishment sin acoplar al modelo de dominio.
/// </summary>
/// <param name="SunatCode">Código de establecimiento SUNAT (4 dígitos, ej. "0000").</param>
/// <param name="EstablishmentTypeRaw">Tipo tal como viene (ej. "MA. CASA MATRIZ") — parsear con helper.</param>
/// <param name="EconomicActivity">Actividad económica principal del establecimiento.</param>
/// <param name="Address">Dirección abreviada.</param>
/// <param name="FullAddress">Dirección completa con depto/prov/dist.</param>
/// <param name="Department">Nombre del departamento.</param>
/// <param name="Province">Nombre de la provincia.</param>
/// <param name="District">Nombre del distrito.</param>
/// <param name="UbigeoSunat">Código ubigeo más específico disponible (2, 4 o 6 dígitos según el nivel).</param>
/// <param name="UbigeoAccumulated">Array acumulado ej. ["15", "1501", "150122"]. Útil para conocer hasta qué nivel resolvió SUNAT.</param>
public record EstablishmentLookupResult(
    string SunatCode,
    string? EstablishmentTypeRaw,
    string? EconomicActivity,
    string? Address,
    string? FullAddress,
    string? Department,
    string? Province,
    string? District,
    string? UbigeoSunat,
    IReadOnlyList<string>? UbigeoAccumulated
);
