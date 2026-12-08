using FluentValidation;
using MediatR;
using Sales.Application.Bookings.Dtos;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Services.Commands;

public sealed record DeleteBookingServiceCommand(Guid BookingId, Guid ServiceLineId)
    : IRequest<MessageResponse>;

public sealed class DeleteBookingServiceValidator : AbstractValidator<DeleteBookingServiceCommand>
{
    public DeleteBookingServiceValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.ServiceLineId).NotEmpty();
    }
}

public sealed class DeleteBookingServiceHandler(
    IUnitOfWork uow,
    IValidator<DeleteBookingServiceCommand> validator,
    IBookingRepository bookings,
    IBookingServiceRepository servicesRepo
) : CommandHandler<DeleteBookingServiceCommand, MessageResponse>(uow, validator)
{
    protected override async Task<MessageResponse> Execute(
        DeleteBookingServiceCommand request,
        CancellationToken ct
    )
    {
        var booking = await bookings.FindByIdAsync(request.BookingId, ct);
        if (booking is null)
            throw new NotFoundException($"Reserva con Id '{request.BookingId}' no encontrada.");
        if (!booking.CanEdit)
            throw new ConflictException(
                "Solo se pueden eliminar servicios mientras la reserva esté en estado Cotización."
            );

        var entity = await servicesRepo.FindByIdAsync(request.ServiceLineId, ct);
        if (entity is null || entity.BookingId != request.BookingId)
            throw new NotFoundException(
                $"Línea de servicio con Id '{request.ServiceLineId}' no encontrada."
            );

        servicesRepo.Remove(entity);
        return new MessageResponse("Servicio eliminado correctamente.");
    }
}
