using Billing.Domain.Entities;
using Setup.Domain.Repositories;

namespace Billing.Domain.Repositories;

public interface IPaymentRepository : IEntityRepository<Payment>
{
    Task<IReadOnlyList<Payment>> ListByHolderAsync(
        Guid paymentHolderId,
        CancellationToken ct = default
    );

    /// <summary>Abonos de todos los titulares de la reserva, para armar el estado de cuenta.</summary>
    Task<IReadOnlyList<Payment>> ListByBookingAsync(Guid bookingId, CancellationToken ct = default);

    /// <summary>
    /// Lo efectivamente cobrado a ese titular: suma de <c>ConvertedAmount</c> de los abonos
    /// aprobados y activos. Nunca suma <c>Amount</c>, que puede venir en otra moneda.
    /// </summary>
    Task<decimal> SumApprovedAmountAsync(Guid paymentHolderId, CancellationToken ct = default);

    /// <summary>
    /// Movimientos de todas las reservas, para la bandeja de verificación. Trae cargados el
    /// titular y su reserva: sin ese contexto un revisor no puede decidir sin abrir la ficha.
    /// </summary>
    Task<(IReadOnlyList<Payment> Items, int Total)> SearchAsync(
        string? status,
        string? search,
        DateTimeOffset? dateFrom,
        DateTimeOffset? dateTo,
        int page,
        int pageSize,
        CancellationToken ct = default
    );

    /// <summary>Igual que el anterior pero por titular, en una sola consulta.</summary>
    Task<IReadOnlyDictionary<Guid, decimal>> SumApprovedAmountByHoldersAsync(
        IReadOnlyCollection<Guid> paymentHolderIds,
        CancellationToken ct = default
    );
}
