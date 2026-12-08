using MediatR;
using Sales.Application.Bookings.Services.Dtos;
using Sales.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Services.Queries;

public sealed record GetBookingServicesQuery(Guid BookingId)
    : IRequest<IReadOnlyList<BookingServiceResponse>>;

public sealed class GetBookingServicesHandler(
    IBookingRepository bookings,
    IBookingServiceRepository servicesRepo
) : IRequestHandler<GetBookingServicesQuery, IReadOnlyList<BookingServiceResponse>>
{
    public async Task<IReadOnlyList<BookingServiceResponse>> Handle(
        GetBookingServicesQuery request,
        CancellationToken ct
    )
    {
        var booking = await bookings.FindByIdAsync(request.BookingId, ct);
        if (booking is null)
            throw new NotFoundException($"Reserva con Id '{request.BookingId}' no encontrada.");

        var list = await servicesRepo.ListByBookingAsync(request.BookingId, ct);
        return list.Select(x => x.ToResponse()).ToList();
    }
}
