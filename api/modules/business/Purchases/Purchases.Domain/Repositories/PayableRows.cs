namespace Purchases.Domain.Repositories;

/// <summary>
/// Una orden con saldo pendiente, para cuentas por pagar. Vive en Domain porque es lo que el
/// repositorio sabe devolver (mismo criterio que <c>BookingReceivable</c> en Billing); la
/// Application la traduce a su DTO.
/// </summary>
public sealed record PayableOrder(
    Guid PurchaseOrderId,
    string Code,
    Guid BookingId,
    string BookingCode,
    Guid SupplierId,
    string SupplierName,
    Guid CurrencyId,
    string CurrencyCode,
    string Status,
    DateOnly? PaymentDueDate,
    decimal TotalAmount,
    decimal PaidAmount
);

/// <summary>Saldo pendiente de una moneda sobre TODAS las órdenes del filtro, no sólo la página.</summary>
public sealed record PayableCurrencyTotal(
    Guid CurrencyId,
    string CurrencyCode,
    int OrderCount,
    decimal Balance
);
