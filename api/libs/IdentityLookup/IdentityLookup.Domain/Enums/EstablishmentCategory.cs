namespace IdentityLookup.Domain.Enums;

/// <summary>
/// Discrimina si un establecimiento es el domicilio fiscal (código 0000)
/// o un establecimiento anexo (sucursal, oficina, almacén, etc.).
/// </summary>
public enum EstablishmentCategory
{
    FiscalDomicile,
    AnnexEstablishment,
}
