using FluentValidation;
using MediatR;
using Passengers.Application.Dtos;
using Passengers.Domain.Entities;
using Passengers.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Passengers.Application.Passengers.Commands;

/// <summary>
/// Edita la ficha completa de un pasajero. Es la operación que usa la grilla al salir del foco de
/// una fila, así que llega todo junto aunque haya cambiado un solo campo.
/// </summary>
public sealed record UpdatePassengerCommand(
    Guid PassengerId,
    string FullName,
    string? Nationality,
    string? DocumentType,
    string? DocumentNumber,
    DateOnly? BirthDate,
    string? PickupLocation,
    string? DietaryRestrictions,
    string? MedicalNotes,
    string? EmergencyContactName,
    string? EmergencyContactPhone
) : IRequest<PassengerResponse>;

public sealed class UpdatePassengerCommandValidator : AbstractValidator<UpdatePassengerCommand>
{
    public UpdatePassengerCommandValidator()
    {
        RuleFor(x => x.PassengerId).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(Passenger.FullNameMaxLength);
        RuleFor(x => x.Nationality).MaximumLength(Passenger.NationalityMaxLength);
        RuleFor(x => x.DocumentType).MaximumLength(Passenger.DocumentTypeMaxLength);
        RuleFor(x => x.DocumentNumber).MaximumLength(Passenger.DocumentNumberMaxLength);
        RuleFor(x => x.PickupLocation).MaximumLength(Passenger.PickupLocationMaxLength);
        RuleFor(x => x.EmergencyContactName).MaximumLength(Passenger.EmergencyContactNameMaxLength);
        RuleFor(x => x.EmergencyContactPhone)
            .MaximumLength(Passenger.EmergencyContactPhoneMaxLength);
    }
}

public sealed class UpdatePassengerCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdatePassengerCommand> validator,
    IPassengerRepository passengers
) : CommandHandler<UpdatePassengerCommand, PassengerResponse>(uow, validator)
{
    protected override async Task<PassengerResponse> Execute(
        UpdatePassengerCommand request,
        CancellationToken ct
    )
    {
        var entity =
            await passengers.FindByIdAsync(request.PassengerId, ct)
            ?? throw new NotFoundException(
                $"Pasajero con Id '{request.PassengerId}' no encontrado."
            );

        await PassengerPolicy.EnsureBookingAcceptsPassengersAsync(passengers, entity.BookingId, ct);

        entity.UpdateIdentity(
            request.FullName,
            request.Nationality,
            request.DocumentType,
            request.DocumentNumber,
            request.BirthDate
        );
        entity.UpdateLogistics(
            request.PickupLocation,
            request.DietaryRestrictions,
            request.MedicalNotes,
            request.EmergencyContactName,
            request.EmergencyContactPhone
        );

        return entity.ToResponse();
    }
}
