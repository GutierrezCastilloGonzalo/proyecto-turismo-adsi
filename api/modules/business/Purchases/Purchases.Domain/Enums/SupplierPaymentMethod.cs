namespace Purchases.Domain.Enums;

/// <summary>
/// Cómo salió la plata hacia el proveedor. Propio del módulo (no se reusa el de Billing para no
/// acoplar cobros con pagos). Se guarda como string: aparece en reportes contables.
/// </summary>
public enum SupplierPaymentMethod
{
    Transfer,
    Cash,
    Card,
}
