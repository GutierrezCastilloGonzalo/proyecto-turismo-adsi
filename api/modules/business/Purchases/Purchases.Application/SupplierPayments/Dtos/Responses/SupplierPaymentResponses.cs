using Purchases.Domain.Enums;

namespace Purchases.Application.SupplierPayments.Dtos;

/// <summary>
/// Pago al proveedor, en la moneda de la orden. <c>IsActive</c> false = anulado: se muestra con su
/// <c>VoidReason</c> pero no descuenta saldo. <c>ReceiptUrl</c> null = todavía sin voucher (mismo
/// criterio que los abonos de Billing).
/// </summary>
public sealed record SupplierPaymentResponse(
    Guid Id,
    Guid PurchaseOrderId,
    decimal Amount,
    DateTimeOffset PaymentDate,
    SupplierPaymentMethod Method,
    string? Reference,
    string? ReceiptUrl,
    bool IsActive,
    string? VoidReason,
    DateTimeOffset CreatedAt
);
