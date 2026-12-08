using Billing.Domain.Entities;
using Setup.Domain.Repositories;

namespace Billing.Domain.Repositories;

public interface IPaymentHolderRepository : IEntityRepository<PaymentHolder>
{
    Task<IReadOnlyList<PaymentHolder>> ListByBookingAsync(
        Guid bookingId,
        CancellationToken ct = default
    );

    /// <summary>
    /// Suma lo ya asignado en esa reserva, excluyendo opcionalmente un titular (para validar una
    /// edición sin que el propio titular cuente dos veces). Sólo titulares activos.
    /// </summary>
    Task<decimal> SumAssignedAmountAsync(
        Guid bookingId,
        Guid? excludeHolderId = null,
        CancellationToken ct = default
    );

    /// <summary>
    /// Cuentas por cobrar: reservas con saldo pendiente, ya agregadas y paginadas en SQL. Devuelve
    /// el neto cobrado por reserva junto con su total, para no recorrer reserva por reserva desde
    /// la aplicación.
    /// </summary>
    Task<(IReadOnlyList<BookingReceivable> Items, int Total)> SearchReceivablesAsync(
        string? search,
        bool onlyWithBalance,
        int page,
        int pageSize,
        CancellationToken ct = default
    );
}

/// <summary>
/// Proyección de una reserva con deuda. Vive en Domain porque es lo que el repositorio sabe
/// devolver; la Application la traduce a su DTO.
/// </summary>
public sealed record BookingReceivable(
    Guid BookingId,
    string BookingCode,
    string BookingName,
    string CustomerName,
    string Currency,
    decimal TotalAmount,
    decimal PaidAmount,
    DateOnly? TravelDate,
    string BookingStatus
);
