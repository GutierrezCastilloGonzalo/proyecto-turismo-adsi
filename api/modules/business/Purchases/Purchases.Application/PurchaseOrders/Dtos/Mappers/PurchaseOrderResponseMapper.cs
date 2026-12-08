using Purchases.Application.SupplierPayments.Dtos;
using Purchases.Domain.Entities;
using Purchases.Domain.Repositories;

namespace Purchases.Application.PurchaseOrders.Dtos;

public static class PurchaseOrderResponseMapper
{
    /// <summary>
    /// Nombres y estado de la reserva llegan como argumento y no por navegación: una orden recién
    /// creada en el mismo request no tiene <c>Supplier</c>/<c>Currency</c>/<c>Booking</c> cargados.
    /// <paramref name="payments"/>: los de la orden, vigentes y anulados; null = ninguno (una orden
    /// recién generada es un borrador y un borrador no recibe pagos).
    /// </summary>
    public static PurchaseOrderResponse ToResponse(
        this PurchaseOrder entity,
        string? supplierName,
        string? currencyCode,
        decimal paidAmount,
        bool bookingIsCancelled,
        string? bookingCode = null,
        IReadOnlyCollection<SupplierPayment>? payments = null
    ) =>
        new(
            entity.Id,
            entity.Code,
            entity.BookingId,
            bookingCode,
            entity.SupplierId,
            supplierName,
            entity.CurrencyId,
            currencyCode,
            entity.Status,
            entity.ConfirmationCode,
            entity.Notes,
            entity.PaymentDueDate,
            entity.TotalAmount,
            paidAmount,
            entity.BalanceFor(paidAmount),
            entity.PaymentStatusFor(paidAmount),
            entity.RequiresSupplierRefund(paidAmount),
            bookingIsCancelled && entity.IsLive,
            entity.SentAt,
            entity.ConfirmedAt,
            entity.CancelledAt,
            entity.CancellationReason,
            [
                .. entity
                    .Lines.OrderBy(l => l.DayNumber)
                    .ThenBy(l => l.CreatedAt)
                    .ThenBy(l => l.Id)
                    .Select(l => l.ToResponse()),
            ],
            [
                .. (payments ?? [])
                    .OrderByDescending(p => p.PaymentDate)
                    .ThenByDescending(p => p.CreatedAt)
                    .ThenBy(p => p.Id)
                    .Select(p => p.ToResponse()),
            ],
            entity.CreatedAt,
            entity.UpdatedAt
        );

    /// <summary>
    /// Saldo, estado de pago y avisos con las reglas estáticas de <see cref="PurchaseOrder"/>,
    /// las mismas que usa la entidad.
    /// </summary>
    public static PurchaseOrderSummaryResponse ToResponse(this PurchaseOrderSummaryRow row) =>
        new(
            row.Id,
            row.Code,
            row.Status,
            row.BookingId,
            row.BookingCode,
            row.SupplierId,
            row.SupplierName,
            row.CurrencyId,
            row.CurrencyCode,
            row.PaymentDueDate,
            row.TotalAmount,
            row.PaidAmount,
            PurchaseOrder.BalanceOf(row.Status, row.TotalAmount, row.PaidAmount),
            PurchaseOrder.PaymentStatusOf(row.TotalAmount, row.PaidAmount),
            PurchaseOrder.RequiresSupplierRefundOf(row.Status, row.PaidAmount),
            row.BookingIsCancelled && row.Status != PurchaseOrder.StatusCancelled,
            row.SentAt,
            row.CreatedAt
        );

    public static PurchaseOrderLineResponse ToResponse(this PurchaseOrderLine entity) =>
        new(
            entity.Id,
            entity.BookingItineraryCostId,
            entity.ServiceId,
            entity.ServiceName,
            entity.DayNumber,
            entity.ServiceDate,
            entity.BillingUnit,
            entity.Quantity,
            entity.UnitPrice,
            entity.LineTotal
        );
}
