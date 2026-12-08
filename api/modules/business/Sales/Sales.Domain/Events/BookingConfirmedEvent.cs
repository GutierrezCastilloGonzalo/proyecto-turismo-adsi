using Setup.Domain.Events;

namespace Sales.Domain.Events;

/// <summary>
/// La reserva pasó a estado Confirmada. Existe para que Operaciones pueda clonar el molde de
/// costos del tour (<c>suppliers.itinerary_costs</c>) en <c>operations.booking_services</c> sin
/// que Ventas sepa que Operaciones existe — misma dirección y mismo motivo que
/// <see cref="BookingBecameChargeableEvent"/> con Billing. Pre-commit porque el clonado debe
/// quedar en la misma transacción que la confirmación: una reserva confirmada sin sus tareas de
/// compra sería un estado intermedio que nadie debería poder observar.
/// </summary>
public sealed record BookingConfirmedEvent(Guid BookingId) : PreCommitDomainEvent;
