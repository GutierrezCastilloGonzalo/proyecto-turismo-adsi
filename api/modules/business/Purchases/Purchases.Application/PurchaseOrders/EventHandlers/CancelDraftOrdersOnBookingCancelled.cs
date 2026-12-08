using MediatR;
using Purchases.Domain.Entities;
using Purchases.Domain.Repositories;
using Sales.Domain.Events;

namespace Purchases.Application.PurchaseOrders.EventHandlers;

/// <summary>
/// Al cancelarse la reserva, anula sus órdenes en BORRADOR con un motivo automático: todavía no
/// se le pidió nada al proveedor, así que no hay a quién avisar, y anularlas suelta los costos.
/// Las enviadas y confirmadas NO se tocan: anularlas exige hablar con el proveedor, y la respuesta
/// ya las marca con <c>BookingCancelled</c> para que alguien lo haga. Revivir la reserva no revive
/// nada (no hay evento): se vuelve a generar.
///
/// <para>
/// Pre-commit, dentro de la transacción de la cancelación (dependencia Purchases → Sales, nunca
/// al revés). Supone esa transacción abierta: sin ella los locks de fila se sueltan al terminar
/// cada sentencia y la protección contra una generación en curso no existe. Idempotente (una segunda entrega no encuentra borradores) y defensivo (reserva sin
/// órdenes o inexistente: no hace nada). No depende de eventos que levante
/// <see cref="PurchaseOrder.Cancel"/>: el <c>DomainEventInterceptor</c> junta los eventos una sola
/// vez por guardado, antes de correr este handler.
/// </para>
/// </summary>
public sealed class CancelDraftOrdersOnBookingCancelled(IPurchaseOrderRepository orders)
    : INotificationHandler<BookingCancelledEvent>
{
    public const string AutomaticReason = "Anulada automáticamente: la reserva se canceló.";

    public async Task Handle(BookingCancelledEvent notification, CancellationToken ct)
    {
        // Primero la reserva: si hay una generación en curso (tiene la reserva FOR SHARE), se
        // espera a que confirme y el borrador que creó entra en la lista de abajo.
        await orders.LockBookingForUpdateAsync(notification.BookingId, ct);

        // Rastreadas, con líneas y bloqueadas: el DetachCost de las líneas se persiste y nadie
        // envía un borrador entre que se lee y se anula.
        var bookingOrders = await orders.ListByBookingForUpdateAsync(notification.BookingId, ct);
        foreach (var order in bookingOrders.Where(o => o.Status == PurchaseOrder.StatusDraft))
            order.Cancel(AutomaticReason);
    }
}
