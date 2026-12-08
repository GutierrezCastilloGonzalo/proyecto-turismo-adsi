using Setup.Domain.Events;

namespace Sales.Domain.Events;

/// <summary>
/// La reserva pasó a CANCELLED (desde cotización o confirmada). Existe para que Compras anule los
/// borradores de órdenes de compra de la reserva sin que Ventas sepa que Compras existe — misma
/// dirección que <see cref="BookingConfirmationReversedEvent"/> con Billing. Pre-commit porque la
/// anulación debe quedar en la misma transacción que la cancelación: una reserva cancelada con
/// borradores de compra vivos sería un estado intermedio que nadie debería poder observar.
/// Revivir la reserva no emite nada: lo anulado no revive solo.
/// </summary>
public sealed record BookingCancelledEvent(Guid BookingId) : PreCommitDomainEvent;
