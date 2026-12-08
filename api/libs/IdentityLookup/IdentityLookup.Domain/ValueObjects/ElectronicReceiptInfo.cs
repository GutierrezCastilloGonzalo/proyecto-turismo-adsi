namespace IdentityLookup.Domain.ValueObjects;

/// <summary>
/// Comprobante electrónico que el contribuyente está autorizado a emitir, con la fecha desde que puede emitirlo.
/// Ejemplos SUNAT:
///   - "RECIBO POR HONORARIO (desde 02/08/2017)"
///   - "FACTURA (desde 31/08/2022)"
///   - "BOLETA (desde 10/02/2026)"
/// </summary>
public record ElectronicReceiptInfo(string ReceiptType, DateOnly? Since);
