using FluentValidation;
using MediatR;
using Passengers.Application.Dtos;
using Passengers.Domain.Entities;
using Passengers.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;

namespace Passengers.Application.Passengers.Commands;

/// <summary>
/// Agrega un pasajero a la reserva. Sólo el nombre es obligatorio: el resto llega cuando el
/// titular manda las fotos de los pasaportes.
/// </summary>
public sealed record CreatePassengerCommand(
    Guid BookingId,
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

public sealed class CreatePassengerCommandValidator : AbstractValidator<CreatePassengerCommand>
{
    public CreatePassengerCommandValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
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

public sealed class CreatePassengerCommandHandler(
    IUnitOfWork uow,
    IValidator<CreatePassengerCommand> validator,
    IPassengerRepository passengers
) : CommandHandler<CreatePassengerCommand, PassengerResponse>(uow, validator)
{
    protected override async Task<PassengerResponse> Execute(
        CreatePassengerCommand request,
        CancellationToken ct
    )
    {
        var booking = await PassengerPolicy.EnsureBookingAcceptsPassengersAsync(
            passengers,
            request.BookingId,
            ct
        );

        await PassengerPolicy.EnsureSeatAvailableAsync(
            passengers,
            booking,
            excludePassengerId: null,
            ct
        );

        var entity = new Passenger(request.BookingId, request.FullName);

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

        passengers.Add(entity);

        return entity.ToResponse();
    }
}
