using Billing.Application.Dtos;
using Billing.Domain.Repositories;
using MediatR;
using Sales.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Billing.Application.PaymentHolders.Queries;

/// <summary>
/// Estado de cuenta de la reserva: cuánto se debe, cuánto se asignó, cuánto entró y a quién.
/// Es la lectura que alimenta toda la banda de pagos, en una sola llamada.
/// </summary>
public sealed record GetBookingAccountQuery(Guid BookingId) : IRequest<BookingAccountResponse>;

public sealed class GetBookingAccountQueryHandler(
    IBookingRepository bookings,
    IPaymentHolderRepository holders,
    IPaymentRepository payments
) : IRequestHandler<GetBookingAccountQuery, BookingAccountResponse>
{
    public async Task<BookingAccountResponse> Handle(
        GetBookingAccountQuery request,
        CancellationToken ct
    )
    {
        var booking =
            await bookings.FindByIdAsync(request.BookingId, ct)
            ?? throw new NotFoundException($"Reserva con Id '{request.BookingId}' no encontrada.");

        var holderList = await holders.ListByBookingAsync(request.BookingId, ct);

        // Una sola consulta para el neto de todos los titulares, en vez de una por titular.
        var paidByHolder = await payments.SumApprovedAmountByHoldersAsync(
            [.. holderList.Select(x => x.Id)],
            ct
        );

        var holderResponses = holderList
            .Select(holder =>
                holder.ToResponse(paidByHolder.TryGetValue(holder.Id, out var paid) ? paid : 0m)
            )
            .ToList();

        var movements = await payments.ListByBookingAsync(request.BookingId, ct);

        var assigned = holderList.Where(x => x.IsActive).Sum(x => x.AssignedAmount);
        var totalPaid = holderResponses.Sum(x => x.PaidAmount);

        return new BookingAccountResponse(
            booking.Id,
            booking.MainCurrency,
            booking.TotalAmount,
            assigned,
            totalPaid,
            booking.TotalAmount - totalPaid,
            // Se informa, no se corrige: si el total cambió después de repartir, lo resuelve una
            // persona decidiendo a quién le toca la diferencia.
            assigned == booking.TotalAmount,
            holderResponses,
            [.. movements.Select(x => x.ToResponse())]
        );
    }
}
