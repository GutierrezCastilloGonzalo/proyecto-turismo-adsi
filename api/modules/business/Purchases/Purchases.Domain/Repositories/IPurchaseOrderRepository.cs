using Purchases.Domain.Entities;
using Setup.Domain.Repositories;

namespace Purchases.Domain.Repositories;

/// <summary>
/// Repositorio de órdenes de compra.
///
/// <para>
/// <b>Contrato de locks</b> (ley para todo comando de Purchases, pagos incluidos): un comando que
/// cambia una orden o depende de su estado/total la carga con
/// <see cref="FindDetailByIdForUpdateAsync"/>, nunca con <c>FindDetailByIdAsync</c>/<c>FindByIdAsync</c>.
/// Orden fijo para no tener deadlocks: advisory lock <c>purchase-order-code-gen</c> → fila de la
/// reserva (<see cref="LockBookingForShareAsync"/> o <see cref="LockBookingForUpdateAsync"/>) →
/// filas de órdenes. Nunca bloquear la reserva después de una orden. Registrar un pago: bloquear la
/// orden y recién entonces sumar lo pagado y validar el tope. Anular un pago: leer su orden sin
/// rastrear, bloquear la orden y recién entonces cargar el pago. Adjuntar un voucher no toma lock.
/// </para>
/// </summary>
public interface IPurchaseOrderRepository : IEntityRepository<PurchaseOrder>
{
    /// <summary>
    /// Órdenes de la reserva con líneas, proveedor (y su persona) y moneda cargados, rastreadas,
    /// en orden de creación.
    /// </summary>
    Task<IReadOnlyList<PurchaseOrder>> ListByBookingAsync(
        Guid bookingId,
        CancellationToken ct = default
    );

    /// <summary>
    /// Una orden con todo lo que pinta su respuesta: líneas, proveedor (y su persona), moneda y
    /// reserva. Rastreada: los comandos la modifican y guardan.
    /// </summary>
    Task<PurchaseOrder?> FindDetailByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Como <see cref="FindDetailByIdAsync"/>, pero ANTES de leer toma el lock de fila de la orden
    /// (<c>SELECT … FOR UPDATE</c> en <c>purchases.purchase_orders</c>). Dos comandos sobre la
    /// misma orden quedan en fila: el segundo espera a que el primero confirme y lee lo que éste
    /// dejó (en READ COMMITTED cada sentencia ve lo último confirmado), en vez de pisarlo con una
    /// foto vieja. <c>xmin</c> no sirve como token: un pago no toca la fila de la orden.
    ///
    /// <para>
    /// Debe llamarse dentro de la transacción del <c>CommandHandler</c> (el lock dura hasta el
    /// commit; sin transacción se suelta al terminar la sentencia) y antes de cualquier otra
    /// lectura de esa orden en el mismo contexto (una orden ya rastreada no se vuelve a leer).
    /// Todo comando que cambie una orden o dependa de su estado/total la carga por acá: edición
    /// del borrador, transiciones y los pagos al proveedor (registrar/anular, Roger), que tienen
    /// que sumar lo pagado con la orden bloqueada para no sobrepagar.
    /// </para>
    /// </summary>
    Task<PurchaseOrder?> FindDetailByIdForUpdateAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Como <see cref="ListByBookingAsync"/>, pero antes bloquea (<c>FOR UPDATE</c>) todas las
    /// órdenes de la reserva. Mismas reglas que <see cref="FindDetailByIdForUpdateAsync"/>.
    /// </summary>
    Task<IReadOnlyList<PurchaseOrder>> ListByBookingForUpdateAsync(
        Guid bookingId,
        CancellationToken ct = default
    );

    /// <summary>
    /// <c>SELECT … FOR SHARE</c> sobre la fila de la reserva en <c>sales.bookings</c>: mientras
    /// dure la transacción nadie puede cambiar la reserva (cancelarla incluida), y si alguien la
    /// está cambiando, espera a que confirme. Llamarlo ANTES de leer la reserva.
    /// </summary>
    Task LockBookingForShareAsync(Guid bookingId, CancellationToken ct = default);

    /// <summary>
    /// <c>SELECT … FOR NO KEY UPDATE</c> sobre la fila de la reserva (el mismo lock que toma el
    /// UPDATE que la cancela). Lo usa el handler de la cancelación ANTES de listar las órdenes:
    /// choca con el <see cref="LockBookingForShareAsync"/> de una generación en curso, así que
    /// espera a que ésta confirme y ve el borrador que creó.
    /// </summary>
    Task LockBookingForUpdateAsync(Guid bookingId, CancellationToken ct = default);

    /// <summary>Cuántas órdenes llevan código del año, para el siguiente <c>OC-AAAA-NNNN</c>.</summary>
    Task<int> CountByYearAsync(int year, CancellationToken ct = default);

    /// <summary>
    /// Cuentas por pagar: órdenes SENT/CONFIRMED con saldo &gt; 0, donde saldo = total − pagos
    /// vigentes (la regla de <see cref="PurchaseOrder.BalanceFor"/> para una orden viva), todo
    /// calculado en SQL. <paramref name="dueBefore"/> incluye ese día y deja afuera las órdenes sin
    /// vencimiento. Orden: vencimiento (las sin vencimiento al final) y código. <c>Totals</c> suma
    /// el saldo por moneda de todas las filas del filtro, no sólo de la página. Sin rastrear.
    /// </summary>
    Task<(
        IReadOnlyList<PayableOrder> Items,
        int Total,
        IReadOnlyList<PayableCurrencyTotal> Totals
    )> SearchPayablesAsync(
        Guid? supplierId,
        Guid? currencyId,
        DateOnly? dueBefore,
        int page,
        int pageSize,
        CancellationToken ct = default
    );

    /// <summary>
    /// Órdenes en cualquier estado (anuladas incluidas), opcionalmente de un proveedor y/o de un
    /// estado, de la más nueva a la más vieja (<c>CreatedAt</c> y después código, descendentes).
    /// Lo pagado = suma de pagos vigentes, calculada en SQL como en
    /// <see cref="SearchPayablesAsync"/>. <paramref name="status"/> vacío = todos. Sin rastrear.
    /// </summary>
    Task<(IReadOnlyList<PurchaseOrderSummaryRow> Items, int Total)> SearchAsync(
        Guid? supplierId,
        string? status,
        int page,
        int pageSize,
        CancellationToken ct = default
    );
}
