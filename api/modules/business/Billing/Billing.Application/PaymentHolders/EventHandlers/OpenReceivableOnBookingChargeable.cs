using Billing.Domain.Entities;
using Billing.Domain.Repositories;
using MediatR;
using Sales.Domain.Events;
using Sales.Domain.Repositories;

namespace Billing.Application.PaymentHolders.EventHandlers;

/// <summary>
/// Abre la cuenta por cobrar en cuanto la reserva tiene algo que cobrar: un titular con el cliente
/// y el 100% del total. El caso normal es ese —una sola persona responde por todo— y obligar al
/// asesor a crearlo a mano en cada reserva sería un paso vacío que además se olvida.
///
/// <para>
/// Si el asesor después reparte la deuda entre varios titulares, edita este y agrega los que haga
/// falta. No se vuelve a tocar solo: mover una cuenta por cobrar sin que nadie lo pida es peor que
/// mostrar un descuadre.
/// </para>
/// </summary>
public sealed class OpenReceivableOnBookingChargeable(
    IPaymentHolderRepository holders,
    ICustomerRepository customers
) : INotificationHandler<BookingBecameChargeableEvent>
{
    public async Task Handle(BookingBecameChargeableEvent notification, CancellationToken ct)
    {
        // Defensivo: el evento se dispara en el cruce de cero a positivo, pero si alguna vez se
        // disparara dos veces no deberían nacer dos cuentas activas para la misma reserva.
        // Si la reserva fue revertida antes, los titulares previos quedaron inactivos y sí debe
        // abrirse uno nuevo con el total actualizado.
        var existing = await holders.ListByBookingAsync(notification.BookingId, ct);
        if (existing.Any(x => x.IsActive))
            return;

        var customer = await customers.FindByIdAsync(notification.CustomerId, ct);
        if (customer is null)
            return;

        holders.Add(
            new PaymentHolder(
                notification.BookingId,
                customer.Person.DisplayName,
                notification.TotalAmount
            )
        );
    }
}
