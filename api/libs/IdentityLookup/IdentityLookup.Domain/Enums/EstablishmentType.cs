namespace IdentityLookup.Domain.Enums;

/// <summary>
/// Tipo de Establecimiento ante SUNAT (Formulario 2046).
/// Clasifica el tipo operativo de cada establecimiento declarado.
/// Código SUNAT de 2 letras en <see cref="ValueObjects.EstablishmentTypeInfo"/>.
/// Fuente: docs/establecimientos-fiscales-i-2046.pdf
/// </summary>
public enum EstablishmentType
{
    HeadOffice, // MA — Casa Matriz
    Branch, // SU — Sucursal
    Agency, // AG — Agencia
    CommercialPremises, // LO — Local Comercial o de Servicios
    ProductionSite, // PR — Sede Productiva
    Warehouse, // DE — Depósito (Almacén)
    AdministrativeOffice, // OF — Oficina Administrativa
}
