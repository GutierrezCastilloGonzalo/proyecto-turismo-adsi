namespace IdentityLookup.Domain.ValueObjects;

/// <summary>
/// Sistema de Emisión Electrónica autorizado al contribuyente, con su fecha de alta.
/// Ejemplos SUNAT:
///   - "FACTURA PORTAL DESDE 31/08/2022"
///   - "RECIBOS POR HONORARIOS AFILIADO DESDE 02/08/2017"
///   - "DESDE LOS SISTEMAS DEL CONTRIBUYENTE. AUTORIZ DESDE 10/02/2026"
/// </summary>
public record ElectronicEmissionInfo(string Description, DateOnly? Since);
