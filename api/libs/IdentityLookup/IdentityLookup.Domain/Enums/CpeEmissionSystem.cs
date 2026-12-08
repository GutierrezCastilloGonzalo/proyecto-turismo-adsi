namespace IdentityLookup.Domain.Enums;

/// <summary>
/// Sistema de Emisión de Comprobante ante SUNAT.
/// Indica cómo el contribuyente emite sus comprobantes de pago.
/// </summary>
public enum CpeEmissionSystem
{
    Manual, // "MANUAL"
    Mechanized, // "MECANIZADO"
    Computerized, // "COMPUTARIZADO"
}
