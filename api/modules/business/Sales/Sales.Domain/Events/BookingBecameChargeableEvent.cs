using Setup.Domain.Events;

namespace Sales.Domain.Events;

/// <summary>
/// La reserva pasó de no tener nada que cobrar a tener un total positivo. Se dispara una sola vez,
/// al agregarse la primera línea.
///
/// <para>
/// Existe para que Cobranzas pueda abrir la cuenta por cobrar sin que Ventas sepa que Cobranzas
/// existe: la dependencia va de Billing hacia Sales, nunca al revés. Es pre-commit para que el
/// titular se cree dentro de la misma transacción — una reserva con líneas y sin titular sería un
/// estado intermedio que nadie debería poder observar.
/// </para>
/// </summary>
public sealed record BookingBecameChargeableEvent(
    Guid BookingId,
    Guid CustomerId,
    decimal TotalAmount
) : PreCommitDomainEvent;
