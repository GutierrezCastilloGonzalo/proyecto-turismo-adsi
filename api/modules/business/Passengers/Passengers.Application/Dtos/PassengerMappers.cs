using Passengers.Domain.Entities;

namespace Passengers.Application.Dtos;

public static class PassengerMappers
{
    public static PassengerResponse ToResponse(this Passenger passenger) =>
        new(
            passenger.Id,
            passenger.BookingId,
            passenger.FullName,
            passenger.Nationality,
            passenger.DocumentType,
            passenger.DocumentNumber,
            passenger.BirthDate,
            passenger.PickupLocation,
            passenger.DietaryRestrictions,
            passenger.MedicalNotes,
            passenger.EmergencyContactName,
            passenger.EmergencyContactPhone,
            passenger.IsComplete,
            passenger.IsActive,
            passenger.CreatedAt,
            passenger.UpdatedAt
        );
}
