using Purchases.Application.SupplierPayments.Dtos;

namespace Purchases.Application.PurchaseOrders.Dtos;

/// <summary>
/// Foto del costo al generar la orden. <c>BookingItineraryCostId</c> null = la orden se anuló y
/// el costo quedó libre.
/// </summary>
public sealed record PurchaseOrderLineResponse(
    Guid Id,
    Guid? BookingItineraryCostId,
    Guid ServiceId,
    string ServiceName,
    int DayNumber,
    DateOnly? ServiceDate,
    string BillingUnit,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotal
);

/// <summary>
/// Orden de compra con sus derivados de pago. <c>PaidAmount</c> suma sólo pagos vigentes;
/// <c>Balance</c> = total − pagado, y 0 si la orden está anulada (no se le debe nada);
/// <c>PaymentStatus</c> UNPAID / PARTIAL / PAID según lo pagado contra el total, también en una
/// anulada.
/// <c>RequiresSupplierRefund</c>: anulada con plata entregada. <c>BookingCancelled</c>: la
/// reserva se canceló y esta orden sigue viva (hay que anularla con el proveedor).
/// <c>Payments</c>: todos sus pagos, vigentes y anulados, del más reciente al más viejo (vacío en
/// un borrador: sólo SENT/CONFIRMED reciben pagos).
/// </summary>
public sealed record PurchaseOrderResponse(
    Guid Id,
    string Code,
    Guid BookingId,
    /// <summary>Código legible de la reserva (<c>BK-2026-0007</c>).</summary>
    string? BookingCode,
    Guid SupplierId,
    string? SupplierName,
    Guid CurrencyId,
    string? CurrencyCode,
    string Status,
    string? ConfirmationCode,
    string? Notes,
    DateOnly? PaymentDueDate,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal Balance,
    string PaymentStatus,
    bool RequiresSupplierRefund,
    bool BookingCancelled,
    DateTimeOffset? SentAt,
    DateTimeOffset? ConfirmedAt,
    DateTimeOffset? CancelledAt,
    string? CancellationReason,
    IReadOnlyList<PurchaseOrderLineResponse> Lines,
    IReadOnlyList<SupplierPaymentResponse> Payments,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

/// <summary>
/// Fila del listado de órdenes (sección "Órdenes de compra/servicios" de la ficha del
/// proveedor): sin líneas ni pagos.
/// <c>PaidAmount</c>, <c>Balance</c>, <c>PaymentStatus</c>, <c>RequiresSupplierRefund</c> y
/// <c>BookingCancelled</c> siguen las mismas reglas que en <see cref="PurchaseOrderResponse"/>
/// (una anulada tiene saldo 0).
/// </summary>
public sealed record PurchaseOrderSummaryResponse(
    Guid Id,
    string Code,
    string Status,
    Guid BookingId,
    string BookingCode,
    Guid SupplierId,
    string SupplierName,
    Guid CurrencyId,
    string CurrencyCode,
    DateOnly? PaymentDueDate,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal Balance,
    string PaymentStatus,
    bool RequiresSupplierRefund,
    bool BookingCancelled,
    DateTimeOffset? SentAt,
    DateTimeOffset CreatedAt
);

/// <summary>Costo que la generación no tomó: <c>NO_SUPPLIER</c>, <c>FREE</c> o <c>ALREADY_ORDERED</c>.</summary>
public sealed record SkippedCostResponse(Guid CostId, string Reason);

/// <summary>
/// <c>Created</c>: órdenes nuevas. <c>Updated</c>: borradores que ya existían y recibieron
/// líneas. <c>Skipped</c>: lo que no se compró y por qué, para el resumen del admin.
/// </summary>
public sealed record GeneratePurchaseOrdersResponse(
    IReadOnlyList<PurchaseOrderResponse> Created,
    IReadOnlyList<PurchaseOrderResponse> Updated,
    IReadOnlyList<SkippedCostResponse> Skipped
);
