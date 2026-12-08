using FluentValidation;
using MediatR;
using Sales.Application.Bookings.Dtos;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Services.Commands;

public sealed record ReorderBookingServicesCommand(Guid BookingId, IReadOnlyList<Guid> OrderedIds)
    : IRequest<MessageResponse>;

public sealed class ReorderBookingServicesValidator
    : AbstractValidator<ReorderBookingServicesCommand>
{
    public ReorderBookingServicesValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.OrderedIds).NotNull();
    }
}

public sealed class ReorderBookingServicesHandler(
    IUnitOfWork uow,
    IValidator<ReorderBookingServicesCommand> validator,
    IBookingRepository bookings,
    IBookingServiceRepository servicesRepo
) : CommandHandler<ReorderBookingServicesCommand, MessageResponse>(uow, validator)
{
    protected override async Task<MessageResponse> Execute(
        ReorderBookingServicesCommand request,
        CancellationToken ct
    )
    {
        var booking = await bookings.FindByIdAsync(request.BookingId, ct);
        if (booking is null)
            throw new NotFoundException($"Reserva con Id '{request.BookingId}' no encontrada.");
        if (!booking.CanEdit)
            throw new ConflictException(
                "Solo se pueden reordenar servicios mientras la reserva esté en estado Cotización."
            );

        var existing = await servicesRepo.ListByBookingAsync(request.BookingId, ct);
        var map = existing.ToDictionary(x => x.Id);

        for (var i = 0; i < request.OrderedIds.Count; i++)
        {
            var id = request.OrderedIds[i];
            if (map.TryGetValue(id, out var item))
            {
                item.SetSortOrder(i + 1);
            }
        }

        return new MessageResponse("Orden de servicios actualizado correctamente.");
    }
}
