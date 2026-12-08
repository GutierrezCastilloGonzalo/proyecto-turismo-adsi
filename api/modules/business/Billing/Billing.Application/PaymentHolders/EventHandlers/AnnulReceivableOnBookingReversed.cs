using Billing.Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Sales.Domain.Entities;
using Sales.Domain.Events;
using Setup.Application.Common;

namespace Billing.Application.PaymentHolders.EventHandlers;

/// <summary>
/// Anula la cuenta por cobrar cuando una confirmación se revierte: desactiva los titulares y
/// rechaza los movimientos que sigan en verificación. Los aprobados SE CONSERVAN (la plata ya
/// entró al banco: revertirla es una devolución manual, no un cambio de estado) y se marca
/// <c>requiresManualRefund</c> en la auditoría para que el admin alerte.
/// Espejo de <see cref="OpenReceivableOnBookingChargeable"/>: idempotente y defensivo, misma
/// transacción (pre-commit), dependencia Billing→Sales.
/// </summary>
public sealed class AnnulReceivableOnBookingReversed(
    IUnitOfWork uow,
    IPaymentHolderRepository holders,
    IPaymentRepository payments
) : INotificationHandler<BookingConfirmationReversedEvent>
{
    public async Task Handle(BookingConfirmationReversedEvent notification, CancellationToken ct)
    {
        var bookingHolders = await holders.ListByBookingAsync(notification.BookingId, ct);
        foreach (var holder in bookingHolders)
            holder.Deactivate();

        var bookingPayments = await payments.ListByBookingAsync(notification.BookingId, ct);
        var rejected = 0;
        var approvedKept = 0;
        foreach (var payment in bookingPayments.Where(x => x.IsActive))
        {
            if (payment.IsPending)
            {
                payment.Reject();
                rejected++;
            }
            else if (payment.CountsTowardsBalance)
                approvedKept++;
        }

        var transition = await uow.Query<BookingStatusTransition>()
            .FirstOrDefaultAsync(x => x.Id == notification.ReversalAuditId, ct);
        transition?.AppendSnapshot(
            new Dictionary<string, object>
            {
                ["annulledHolders"] = bookingHolders.Count,
                ["rejectedPayments"] = rejected,
                ["approvedPaymentsKept"] = approvedKept,
                ["requiresManualRefund"] = approvedKept > 0,
            }
        );
    }
}
