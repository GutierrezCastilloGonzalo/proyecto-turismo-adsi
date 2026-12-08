using FluentValidation;
using MediatR;
using Sales.Application.Bookings.Dtos;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Recommendations.Commands;

public sealed record ReorderBookingRecommendationsCommand(
    Guid BookingId,
    IReadOnlyList<Guid> OrderedIds
) : IRequest<MessageResponse>;

public sealed class ReorderBookingRecommendationsValidator
    : AbstractValidator<ReorderBookingRecommendationsCommand>
{
    public ReorderBookingRecommendationsValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.OrderedIds).NotNull();
    }
}

public sealed class ReorderBookingRecommendationsHandler(
    IUnitOfWork uow,
    IValidator<ReorderBookingRecommendationsCommand> validator,
    IBookingRepository bookings,
    IBookingRecommendationRepository recommendationsRepo
) : CommandHandler<ReorderBookingRecommendationsCommand, MessageResponse>(uow, validator)
{
    protected override async Task<MessageResponse> Execute(
        ReorderBookingRecommendationsCommand request,
        CancellationToken ct
    )
    {
        var booking = await bookings.FindByIdAsync(request.BookingId, ct);
        if (booking is null)
            throw new NotFoundException($"Reserva con Id '{request.BookingId}' no encontrada.");
        if (!booking.CanEdit)
            throw new ConflictException(
                "Solo se pueden reordenar recomendaciones mientras la reserva esté en estado Cotización."
            );

        var existing = await recommendationsRepo.ListByBookingAsync(request.BookingId, ct);
        var map = existing.ToDictionary(x => x.Id);

        for (var i = 0; i < request.OrderedIds.Count; i++)
        {
            var id = request.OrderedIds[i];
            if (map.TryGetValue(id, out var item))
            {
                item.SetSortOrder(i + 1);
            }
        }

        return new MessageResponse("Orden de recomendaciones actualizado correctamente.");
    }
}
