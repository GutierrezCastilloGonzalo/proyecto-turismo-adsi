using Purchases.Domain.Entities;
using Setup.Domain.Repositories;

namespace Purchases.Domain.Repositories;

public interface ISupplierPaymentRepository : IEntityRepository<SupplierPayment>
{
    /// <summary>Pagos de la orden, vigentes y anulados, del más reciente al más viejo.</summary>
    Task<IReadOnlyList<SupplierPayment>> ListByOrderAsync(
        Guid purchaseOrderId,
        CancellationToken ct = default
    );

    /// <summary>
    /// Pagos de varias órdenes (vigentes y anulados) en una sola consulta, rastreados como los de
    /// <see cref="ListByOrderAsync"/>. Las órdenes sin pagos no aportan filas.
    /// </summary>
    Task<IReadOnlyList<SupplierPayment>> ListByOrdersAsync(
        IReadOnlyCollection<Guid> purchaseOrderIds,
        CancellationToken ct = default
    );

    /// <summary>
    /// La orden de un pago, sin cargar ni rastrear el pago (proyección); null si el pago no
    /// existe. Anular la usa para bloquear la orden ANTES de leer el pago (contrato de locks en
    /// <see cref="IPurchaseOrderRepository"/>).
    /// </summary>
    Task<Guid?> FindOrderIdAsync(Guid paymentId, CancellationToken ct = default);

    /// <summary>
    /// Lo pagado por orden: suma de <c>Amount</c> de los pagos vigentes, en una sola consulta.
    /// Las órdenes sin pagos no aparecen en el diccionario (tratarlas como 0).
    /// </summary>
    Task<IReadOnlyDictionary<Guid, decimal>> SumActiveByOrdersAsync(
        IReadOnlyCollection<Guid> purchaseOrderIds,
        CancellationToken ct = default
    );
}
