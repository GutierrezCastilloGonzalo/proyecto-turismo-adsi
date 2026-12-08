using MediatR;
using Microsoft.EntityFrameworkCore;
using Sales.Application.ReversalReasons.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.ReversalReasons.Queries;

public sealed record GetBookingTransitionsQuery(Guid BookingId)
    : IRequest<IReadOnlyList<BookingStatusTransitionResponse>>;

public sealed class GetBookingTransitionsHandler(IUnitOfWork uow, IBookingRepository bookings)
    : IRequestHandler<GetBookingTransitionsQuery, IReadOnlyList<BookingStatusTransitionResponse>>
{
    public async Task<IReadOnlyList<BookingStatusTransitionResponse>> Handle(
        GetBookingTransitionsQuery request,
        CancellationToken ct
    )
    {
        var booking = await bookings.FindByIdAsync(request.BookingId, ct);
        if (booking is null)
            throw new NotFoundException($"Reserva con Id '{request.BookingId}' no encontrada.");

        return await uow.Query<BookingStatusTransition>()
            .AsNoTracking()
            .Where(x => x.BookingId == request.BookingId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new BookingStatusTransitionResponse(
                x.Id,
                x.BookingId,
                x.FromStatus,
                x.ToStatus,
                x.ReasonId,
                x.Reason != null ? x.Reason.Name : null,
                x.Detail,
                x.CreatedByAccountId,
                x.SnapshotJson,
                x.CreatedAt
            ))
            .ToListAsync(ct);
    }
}
