using Purchases.Domain.Entities;

namespace Purchases.Application.SupplierPayments.Dtos;

public static class SupplierPaymentResponseMapper
{
    public static SupplierPaymentResponse ToResponse(this SupplierPayment entity) =>
        new(
            entity.Id,
            entity.PurchaseOrderId,
            entity.Amount,
            entity.PaymentDate,
            entity.Method,
            entity.Reference,
            entity.Receipt?.Url,
            entity.IsActive,
            entity.VoidReason,
            entity.CreatedAt
        );
}
