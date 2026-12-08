using FluentValidation;
using MediatR;
using Sales.Application.Bookings.Recommendations.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Recommendations.Commands;

public sealed record CreateBookingRecommendationCommand(
    Guid BookingId,
    string RecommendationText,
    Guid? RecommendationId = null,
    Guid? BookingItemId = null
) : IRequest<BookingRecommendationResponse>;

public sealed class CreateBookingRecommendationValidator
    : AbstractValidator<CreateBookingRecommendationCommand>
{
    public CreateBookingRecommendationValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.RecommendationText)
            .NotEmpty()
            .MaximumLength(BookingRecommendation.RecommendationTextMaxLength)
            .WithMessage(
                $"El texto de la recomendación no puede superar {BookingRecommendation.RecommendationTextMaxLength} caracteres."
            );
    }
}

public sealed class CreateBookingRecommendationHandler(
    IUnitOfWork uow,
    IValidator<CreateBookingRecommendationCommand> validator,
    IBookingRepository bookings,
    IBookingRecommendationRepository recommendationsRepo
)
    : CommandHandler<CreateBookingRecommendationCommand, BookingRecommendationResponse>(
        uow,
        validator
    )
{
    protected override async Task<BookingRecommendationResponse> Execute(
        CreateBookingRecommendationCommand request,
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

        var nextOrder = await recommendationsRepo.MaxOrderAsync(request.BookingId, ct) + 1;
        var entity = BookingRecommendation.Manual(
            request.BookingId,
            request.RecommendationText,
            nextOrder,
            request.BookingItemId,
            request.RecommendationId
        );

        recommendationsRepo.Add(entity);
        return entity.ToResponse();
    }
}
