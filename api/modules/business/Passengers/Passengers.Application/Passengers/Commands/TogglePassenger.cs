using FluentValidation;
using MediatR;
using Passengers.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Passengers.Application.Passengers.Commands;

/// <summary>
/// Archiva o reactiva un pasajero. Archivado libera su asiento en la línea; reactivarlo lo vuelve
/// a ocupar, así que ahí sí hay que revisar que todavía quede cupo.
/// </summary>
public sealed record TogglePassengerCommand(Guid PassengerId, bool IsActive) : IRequest;

public sealed class TogglePassengerCommandValidator : AbstractValidator<TogglePassengerCommand>
{
    public TogglePassengerCommandValidator() => RuleFor(x => x.PassengerId).NotEmpty();
}

public sealed class TogglePassengerCommandHandler(
    IUnitOfWork uow,
    IValidator<TogglePassengerCommand> validator,
    IPassengerRepository passengers
) : CommandHandler<TogglePassengerCommand>(uow, validator)
{
    protected override async Task Execute(TogglePassengerCommand request, CancellationToken ct)
    {
        var entity =
            await passengers.FindByIdUnfilteredAsync(request.PassengerId, ct)
            ?? throw new NotFoundException(
                $"Pasajero con Id '{request.PassengerId}' no encontrado."
            );

        var booking = await PassengerPolicy.EnsureBookingAcceptsPassengersAsync(
            passengers,
            entity.BookingId,
            ct
        );

        if (!request.IsActive)
        {
            entity.Deactivate();
            return;
        }

        // Reactivar vuelve a ocupar cupo en la reserva: si mientras tanto se llenó, no entra.
        await PassengerPolicy.EnsureSeatAvailableAsync(
            passengers,
            booking,
            excludePassengerId: entity.Id,
            ct
        );

        entity.Activate();
    }
}
