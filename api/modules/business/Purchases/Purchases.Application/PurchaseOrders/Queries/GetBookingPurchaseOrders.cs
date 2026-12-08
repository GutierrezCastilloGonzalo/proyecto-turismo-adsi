using MediatR;
using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Domain.Repositories;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Purchases.Application.PurchaseOrders.Queries;

/// <summary>Tab "Compras" de la reserva: todas sus órdenes (anuladas incluidas), con derivados de pago.</summary>
public sealed record GetBookingPurchaseOrdersQuery(Guid BookingId)
    : IRequest<IReadOnlyList<PurchaseOrderResponse>>;

public sealed class GetBookingPurchaseOrdersQueryHandler(
    IBookingRepository bookings,
    IPurchaseOrderRepository orders,
    ISupplierPaymentRepository payments
) : IRequestHandler<GetBookingPurchaseOrdersQuery, IReadOnlyList<PurchaseOrderResponse>>
{
    public async Task<IReadOnlyList<PurchaseOrderResponse>> Handle(
        GetBookingPurchaseOrdersQuery request,
        CancellationToken ct
    )
    {
        var booking =
            await bookings.FindByIdAsync(request.BookingId, ct)
            ?? throw new NotFoundException($"Reserva con Id '{request.BookingId}' no encontrada.");

        var list = await orders.ListByBookingAsync(booking.Id, ct);

        return await PurchaseOrderResponseComposer.ComposeManyAsync(
            list,
            booking.Code,
            booking.Status == Booking.StatusCancelled,
            payments,
            ct
        );
    }
}
