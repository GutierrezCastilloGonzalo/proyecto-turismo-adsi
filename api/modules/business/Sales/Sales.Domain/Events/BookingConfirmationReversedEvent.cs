using Setup.Domain.Events;

namespace Sales.Domain.Events;

/// <summary>
/// Una reserva confirmada volvió a cotización (reversión tediosa con motivo y auditoría).
/// Contrato para Operaciones (Gonzalo): al recibirlo, anular los `booking_services` generados al
/// confirmar. El handler debe ser idempotente (preguntar si ya anuló: puede recibir el evento más
/// de una vez ante reintentos) y defensivo (la reserva puede no existir o ya no estar confirmada).
/// Pre-commit porque la anulación debe quedar en la misma transacción que la reversión: una
/// reserva en QUOTE con tareas de compra vivas sería un estado intermedio que nadie debería poder
/// observar.
/// </summary>
public sealed record BookingConfirmationReversedEvent(Guid BookingId, Guid ReversalAuditId)
    : PreCommitDomainEvent;
