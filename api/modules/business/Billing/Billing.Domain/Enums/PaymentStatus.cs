namespace Billing.Domain.Enums;

/// <summary>
/// Un abono nace <see cref="Verifying"/> porque quien lo registra (el asesor) no es quien lo
/// confirma contra el banco. Sólo <see cref="Approved"/> descuenta deuda.
/// </summary>
public enum PaymentStatus
{
    Verifying,
    Approved,
    Rejected,
}
