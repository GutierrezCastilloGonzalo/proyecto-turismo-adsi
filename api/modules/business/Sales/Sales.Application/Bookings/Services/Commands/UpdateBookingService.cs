using FluentValidation;
using MediatR;
using Sales.Application.Bookings.Services.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Services.Commands;

public sealed record UpdateBookingServiceCommand(
    Guid BookingId,
    Guid ServiceLineId,
    string ServiceName,
    bool IsIncluded,
    string? Notes = null
) : IRequest<BookingServiceResponse>;

public sealed class UpdateBookingServiceValidator : AbstractValidator<UpdateBookingServiceCommand>
{
    public UpdateBookingServiceValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.ServiceLineId).NotEmpty();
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

public sealed class UpdateBookingServiceHandler(
    IUnitOfWork uow,
    IValidator<UpdateBookingServiceCommand> validator,
    IBookingRepository bookings,
    IBookingServiceRepository servicesRepo
) : CommandHandler<UpdateBookingServiceCommand, BookingServiceResponse>(uow, validator)
{
    protected override async Task<BookingServiceResponse> Execute(
        UpdateBookingServiceCommand request,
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

        var entity = await servicesRepo.FindByIdAsync(request.ServiceLineId, ct);
        if (entity is null || entity.BookingId != request.BookingId)
            throw new NotFoundException(
                $"Línea de servicio con Id '{request.ServiceLineId}' no encontrada."
            );

        entity.Update(request.ServiceName, request.IsIncluded, request.Notes);
        return entity.ToResponse();
    }
}
