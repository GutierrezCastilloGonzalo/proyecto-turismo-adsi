using Purchases.Domain.Entities;
using Purchases.Domain.Repositories;
using Sales.Domain.Entities;

namespace Purchases.Application.PurchaseOrders.Dtos;

/// <summary>
/// Arma la respuesta de órdenes ya guardadas: trae sus pagos (vigentes y anulados, una consulta
/// para todas), suma lo pagado con los vigentes y toma nombres de las navegaciones. Las órdenes
/// deben venir con <c>Supplier.Person</c> y <c>Currency</c> cargados
/// (<see cref="IPurchaseOrderRepository.FindDetailByIdAsync"/> o
/// <see cref="IPurchaseOrderRepository.ListByBookingAsync"/>).
///
/// <para>
/// Lo pagado se suma en memoria sobre los pagos que trae la consulta, no con
/// <see cref="ISupplierPaymentRepository.SumActiveByOrdersAsync"/>: un pago anulado en este mismo
/// request sigue vigente en la base hasta el <c>SaveChanges</c>, pero la consulta devuelve su
/// instancia rastreada, que ya está anulada. Un pago recién agregado, en cambio, no vuelve en la
/// consulta: quien lo registra usa <see cref="Compose"/> y lo suma a la lista.
/// </para>
/// </summary>
public static class PurchaseOrderResponseComposer
{
    /// <summary>Para una orden de <see cref="IPurchaseOrderRepository.FindDetailByIdAsync"/> (trae la reserva).</summary>
    public static async Task<PurchaseOrderResponse> ComposeAsync(
        PurchaseOrder order,
        ISupplierPaymentRepository payments,
        CancellationToken ct
    ) => Compose(order, await payments.ListByOrderAsync(order.Id, ct));

    /// <summary>
    /// Como <see cref="ComposeAsync"/>, con los pagos de la orden ya en mano (vigentes y
    /// anulados).
    /// </summary>
    public static PurchaseOrderResponse Compose(
        PurchaseOrder order,
        IReadOnlyCollection<SupplierPayment> orderPayments
    ) =>
        Map(
            order,
            orderPayments,
            order.Booking.Status == Booking.StatusCancelled,
            order.Booking.Code
        );

    /// <summary>Para las órdenes de una misma reserva, cuyo estado ya conoce quien llama.</summary>
    public static async Task<IReadOnlyList<PurchaseOrderResponse>> ComposeManyAsync(
        IReadOnlyList<PurchaseOrder> orders,
        string bookingCode,
        bool bookingIsCancelled,
        ISupplierPaymentRepository payments,
        CancellationToken ct
    )
    {
        var all = await payments.ListByOrdersAsync([.. orders.Select(o => o.Id)], ct);
        var byOrder = all.ToLookup(p => p.PurchaseOrderId);
        return [.. orders.Select(o => Map(o, [.. byOrder[o.Id]], bookingIsCancelled, bookingCode))];
    }

    private static PurchaseOrderResponse Map(
        PurchaseOrder order,
        IReadOnlyCollection<SupplierPayment> orderPayments,
        bool bookingIsCancelled,
        string bookingCode
    ) =>
        order.ToResponse(
            order.Supplier?.Person?.DisplayName,
            order.Currency?.Code,
            orderPayments.Where(p => p.CountsTowardsBalance).Sum(p => p.Amount),
            bookingIsCancelled,
            bookingCode,
            orderPayments
        );
}
