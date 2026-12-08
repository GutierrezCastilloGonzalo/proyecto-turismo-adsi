using MediatR;
using Sales.Application.Bookings.Recommendations.Dtos;
using Sales.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Recommendations.Queries;

public sealed record GetBookingRecommendationsQuery(Guid BookingId)
    : IRequest<IReadOnlyList<BookingRecommendationResponse>>;

public sealed class GetBookingRecommendationsHandler(
    IBookingRepository bookings,
    IBookingRecommendationRepository recommendationsRepo
) : IRequestHandler<GetBookingRecommendationsQuery, IReadOnlyList<BookingRecommendationResponse>>
{
    public async Task<IReadOnlyList<BookingRecommendationResponse>> Handle(
        GetBookingRecommendationsQuery request,
        CancellationToken ct
    )
    {
        var booking = await bookings.FindByIdAsync(request.BookingId, ct);
        if (booking is null)
            throw new NotFoundException($"Reserva con Id '{request.BookingId}' no encontrada.");

        var list = await recommendationsRepo.ListByBookingAsync(request.BookingId, ct);
        return list.Select(x => x.ToResponse()).ToList();
    }
}
