namespace Purchases.Domain.Repositories;

/// <summary>
/// Una orden para un listado (la sección "Órdenes de compra/servicios" de la ficha del
/// proveedor), con lo pagado ya sumado en SQL. Vive en Domain por el mismo motivo que
/// <see cref="PayableOrder"/>; la Application calcula saldo, estado de pago y avisos con las
/// reglas estáticas de <c>PurchaseOrder</c>.
/// </summary>
public sealed record PurchaseOrderSummaryRow(
    Guid Id,
    string Code,
    string Status,
    Guid BookingId,
    string BookingCode,
    bool BookingIsCancelled,
    Guid SupplierId,
    string SupplierName,
    Guid CurrencyId,
    string CurrencyCode,
    DateOnly? PaymentDueDate,
    decimal TotalAmount,
    decimal PaidAmount,
    DateTimeOffset? SentAt,
    DateTimeOffset CreatedAt
);
