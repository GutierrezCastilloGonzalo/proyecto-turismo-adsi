namespace IdentityLookup.Domain.Enums;

/// <summary>
/// Estado del Contribuyente ante SUNAT.
/// Indica si el contribuyente está activo o dado de baja (y bajo qué modalidad).
/// </summary>
public enum ContributorStatus
{
    Active, // "ACTIVO"
    TemporarySuspension, // "SUSPENSION TEMPORAL"
    TerminationByOffice, // "BAJA DE OFICIO"
    ProvisionalTermination, // "BAJA PROVISIONAL"
    DefinitiveTermination, // "BAJA DEFINITIVA"
}
