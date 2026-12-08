namespace IdentityLookup.Domain.Enums;

/// <summary>
/// Condición del Contribuyente ante SUNAT.
/// Refleja si SUNAT puede ubicar al contribuyente en su domicilio fiscal declarado.
/// </summary>
public enum ContributorCondition
{
    Found, // "HABIDO"
    NotLocated, // "NO HALLADO"
    NotFound, // "NO HABIDO"
    Pending, // "PENDIENTE"
}
