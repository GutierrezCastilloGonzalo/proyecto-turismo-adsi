using Purchases.Domain.Enums;

namespace Purchases.Application.SupplierPayments.Dtos;

/// <summary>
/// Pago en la moneda de la orden (sin tipo de cambio). <c>Method</c>: <c>Transfer</c>, <c>Cash</c>
/// o <c>Card</c>, obligatorio (nullable para que faltar sea un 400 y no un <c>Transfer</c>
/// silencioso). <c>Reference</c>: número de operación del banco o del POS.
/// </summary>
public sealed record RegisterSupplierPaymentRequest(
    decimal Amount,
    DateTimeOffset PaymentDate,
    SupplierPaymentMethod? Method,
    string? Reference = null
);

/// <summary>Por qué se anula; queda en el pago a la vista.</summary>
public sealed record VoidSupplierPaymentRequest(string Reason);
