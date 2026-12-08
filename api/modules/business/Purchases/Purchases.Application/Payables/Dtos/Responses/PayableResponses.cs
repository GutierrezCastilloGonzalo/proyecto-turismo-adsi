using Setup.Domain.Pagination;

namespace Purchases.Application.Payables.Dtos;

/// <summary>
/// Una orden con saldo pendiente. <c>Balance</c> = total − pagos vigentes (siempre &gt; 0 en este
/// listado), en la moneda de la orden.
/// </summary>
public sealed record PayableResponse(
    Guid PurchaseOrderId,
    string Code,
    Guid BookingId,
    string BookingCode,
    Guid SupplierId,
    string SupplierName,
    Guid CurrencyId,
    string CurrencyCode,
    string Status,
    DateOnly? PaymentDueDate,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal Balance
);

/// <summary>Saldo pendiente de una moneda sobre todo el filtro (todas las páginas).</summary>
public sealed record PayableCurrencyTotalResponse(
    Guid CurrencyId,
    string CurrencyCode,
    int OrderCount,
    decimal Balance
);

/// <summary>
/// Página de cuentas por pagar con la misma forma que <see cref="PagedResponse{T}"/> (items,
/// total, page, pageSize…) más <c>Totals</c>: el saldo por moneda de todo el filtro, no sólo de la
/// página. Las monedas no se suman entre sí: no hay tipo de cambio en compras.
/// </summary>
public sealed class PayablesResponse : PagedResponse<PayableResponse>
{
    public IReadOnlyList<PayableCurrencyTotalResponse> Totals { get; init; } = [];

    public PayablesResponse() { }

    public PayablesResponse(
        IReadOnlyList<PayableResponse> items,
        int total,
        int page,
        int pageSize,
        IReadOnlyList<PayableCurrencyTotalResponse> totals
    )
        : base(items, total, page, pageSize) => Totals = totals;
}
