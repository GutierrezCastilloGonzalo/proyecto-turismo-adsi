namespace IdentityLookup.Domain.Enums;

/// <summary>
/// Clasificación del RUC según su prefijo de 2 dígitos. SUNAT asigna rangos por tipo de
/// contribuyente — el prefijo gobierna la lógica de derivación, validación y resolución de
/// la persona local. Source: TUO del Código Tributario + Resolución de Superintendencia 210-2004.
/// </summary>
public enum RucKind
{
    /// <summary>"10..." — RUC derivado del DNI (persona natural con o sin negocio).</summary>
    NaturalFromDni,

    /// <summary>"15..." — RUC asignado a persona natural con Carné de Extranjería.</summary>
    NaturalForeignerCard,

    /// <summary>"17..." — RUC asignado a persona natural con Pasaporte o PTP.</summary>
    NaturalPassportOrPtp,

    /// <summary>"20..." — RUC de persona jurídica.</summary>
    LegalEntity,
}
