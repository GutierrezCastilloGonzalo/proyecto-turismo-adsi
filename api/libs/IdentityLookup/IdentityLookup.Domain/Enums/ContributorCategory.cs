namespace IdentityLookup.Domain.Enums;

/// <summary>
/// Categoría gruesa del contribuyente, derivada de ContributorType.
/// Usada para validar el prefijo del RUC y el subtipo de Person asociado al Issuer.
/// </summary>
public enum ContributorCategory
{
    /// <summary>Tipos 01-06 (persona natural, sociedad conyugal, sucesión indivisa). RUC 10/15/17.</summary>
    NaturalPerson,

    /// <summary>Tipos 07-51 (personas jurídicas). RUC 20.</summary>
    LegalEntity,
}
