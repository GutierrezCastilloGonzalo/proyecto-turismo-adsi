using FluentValidation;
using MediatR;
using Sales.Application.Bookings.Recommendations.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Recommendations.Commands;

public sealed record UpdateBookingRecommendationCommand(
    Guid BookingId,
    Guid RecommendationLineId,
    string RecommendationText
) : IRequest<BookingRecommendationResponse>;

public sealed class UpdateBookingRecommendationValidator
    : AbstractValidator<UpdateBookingRecommendationCommand>
{
    public UpdateBookingRecommendationValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.RecommendationLineId).NotEmpty();
        RuleFor(x => x.RecommendationText)
            .NotEmpty()
            .MaximumLength(BookingRecommendation.RecommendationTextMaxLength)
            .WithMessage(
                $"El texto de la recomendación no puede superar {BookingRecommendation.RecommendationTextMaxLength} caracteres."
            );
    }
}

public sealed class UpdateBookingRecommendationHandler(
    IUnitOfWork uow,
    IValidator<UpdateBookingRecommendationCommand> validator,
    IBookingRepository bookings,
    IBookingRecommendationRepository recommendationsRepo
)
    : CommandHandler<UpdateBookingRecommendationCommand, BookingRecommendationResponse>(
        uow,
        validator
    )
{
    protected override async Task<BookingRecommendationResponse> Execute(
        UpdateBookingRecommendationCommand request,
        CancellationToken ct
    )
    {
        var booking = await bookings.FindByIdAsync(request.BookingId, ct);
        if (booking is null)
            throw new NotFoundException($"Reserva con Id '{request.BookingId}' no encontrada.");
        if (!booking.CanEdit)
            throw new ConflictException(
                "Solo se pueden modificar recomendaciones mientras la reserva esté en estado Cotización."
            );

        var entity = await recommendationsRepo.FindByIdAsync(request.RecommendationLineId, ct);
        if (entity is null || entity.BookingId != request.BookingId)
            throw new NotFoundException(
                $"Línea de recomendación con Id '{request.RecommendationLineId}' no encontrada."
            );

        entity.Update(request.RecommendationText);
        return entity.ToResponse();
    }
}
