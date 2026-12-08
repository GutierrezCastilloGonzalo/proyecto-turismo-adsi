using Billing.Domain.Entities;

namespace Billing.Application.Dtos;

public static class BillingMappers
{
    public static PaymentHolderResponse ToResponse(this PaymentHolder entity, decimal paidAmount) =>
        new(
            entity.Id,
            entity.BookingId,
            entity.FullName,
            entity.AssignedAmount,
            paidAmount,
            entity.AssignedAmount - paidAmount,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt
        );

    public static PaymentResponse ToResponse(this Payment entity) =>
        new(
            entity.Id,
            entity.PaymentHolderId,
            entity.ReversesPaymentId,
            entity.Amount,
            entity.Currency,
            entity.ExchangeRate,
            entity.ConvertedAmount,
            entity.PaymentDate,
            entity.Method.ToString(),
            entity.Reference,
            entity.Receipt?.Url,
            entity.Status.ToString(),
            entity.IsActive,
            entity.CreatedAt
        );
}
