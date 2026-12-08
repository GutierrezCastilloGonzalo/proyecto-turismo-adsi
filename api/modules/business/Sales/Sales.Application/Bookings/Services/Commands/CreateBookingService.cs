using FluentValidation;
using MediatR;
using Sales.Application.Bookings.Services.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Services.Commands;

public sealed record CreateBookingServiceCommand(
    Guid BookingId,
    string ServiceName,
    bool IsIncluded,
    string? Notes = null,
    Guid? ServiceId = null,
    Guid? BookingItemId = null
) : IRequest<BookingServiceResponse>;

public sealed class CreateBookingServiceValidator : AbstractValidator<CreateBookingServiceCommand>
{
    public CreateBookingServiceValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.ServiceName)
            .NotEmpty()
            .MaximumLength(BookingService.ServiceNameMaxLength)
            .WithMessage(
                $"El nombre del servicio no puede superar {BookingService.ServiceNameMaxLength} caracteres."
            );
        RuleFor(x => x.Notes)
            .MaximumLength(BookingService.NotesMaxLength)
            .When(x => !string.IsNullOrEmpty(x.Notes))
            .WithMessage(
                $"Las notas no pueden superar {BookingService.NotesMaxLength} caracteres."
            );
    }
}

public sealed class CreateBookingServiceHandler(
    IUnitOfWork uow,
    IValidator<CreateBookingServiceCommand> validator,
    IBookingRepository bookings,
    IBookingServiceRepository servicesRepo
) : CommandHandler<CreateBookingServiceCommand, BookingServiceResponse>(uow, validator)
{
    protected override async Task<BookingServiceResponse> Execute(
        CreateBookingServiceCommand request,
        CancellationToken ct
    )
    {
        var booking = await bookings.FindByIdAsync(request.BookingId, ct);
        if (booking is null)
            throw new NotFoundException($"Reserva con Id '{request.BookingId}' no encontrada.");
        if (!booking.CanEdit)
            throw new ConflictException(
                "Solo se pueden modificar servicios mientras la reserva esté en estado Cotización."
            );

        var nextOrder = await servicesRepo.MaxOrderAsync(request.BookingId, ct) + 1;
        var entity = BookingService.Manual(
            request.BookingId,
            request.ServiceName,
            request.IsIncluded,
            nextOrder,
            request.Notes,
            request.BookingItemId,
            request.ServiceId
        );

        servicesRepo.Add(entity);
        return entity.ToResponse();
    }
}
