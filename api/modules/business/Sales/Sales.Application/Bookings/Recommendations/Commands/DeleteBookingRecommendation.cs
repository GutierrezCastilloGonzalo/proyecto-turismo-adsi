using FluentValidation;
using MediatR;
using Sales.Application.Bookings.Dtos;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Recommendations.Commands;

public sealed record DeleteBookingRecommendationCommand(Guid BookingId, Guid RecommendationLineId)
    : IRequest<MessageResponse>;

public sealed class DeleteBookingRecommendationValidator
    : AbstractValidator<DeleteBookingRecommendationCommand>
{
    public DeleteBookingRecommendationValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.RecommendationLineId).NotEmpty();
    }
}

public sealed class DeleteBookingRecommendationHandler(
    IUnitOfWork uow,
    IValidator<DeleteBookingRecommendationCommand> validator,
    IBookingRepository bookings,
    IBookingRecommendationRepository recommendationsRepo
) : CommandHandler<DeleteBookingRecommendationCommand, MessageResponse>(uow, validator)
{
    protected override async Task<MessageResponse> Execute(
        DeleteBookingRecommendationCommand request,
        CancellationToken ct
    )
    {
        var booking = await bookings.FindByIdAsync(request.BookingId, ct);
        if (booking is null)
            throw new NotFoundException($"Reserva con Id '{request.BookingId}' no encontrada.");
        if (!booking.CanEdit)
            throw new ConflictException(
                "Solo se pueden eliminar recomendaciones mientras la reserva esté en estado Cotización."
            );

        var entity = await recommendationsRepo.FindByIdAsync(request.RecommendationLineId, ct);
        if (entity is null || entity.BookingId != request.BookingId)
            throw new NotFoundException(
                $"Línea de recomendación con Id '{request.RecommendationLineId}' no encontrada."
            );

        recommendationsRepo.Remove(entity);
        return new MessageResponse("Recomendación eliminada correctamente.");
    }
}
