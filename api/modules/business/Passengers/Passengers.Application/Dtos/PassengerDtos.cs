namespace Passengers.Application.Dtos;

public sealed record PassengerResponse(
    Guid Id,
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
    string? EmergencyContactPhone,
    /// <summary>Si la ficha alcanza para un manifiesto. Se calcula, no se guarda.</summary>
    bool IsComplete,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

/// <summary>
/// Todo lo que necesita la pestaña de pasajeros en una sola llamada: el cupo total de la reserva
/// (<c>TotalSeats = PaxCount</c>), cuántos pasajeros hay cargados y los archivados.
/// </summary>
public sealed record BookingRosterResponse(
    Guid BookingId,
    string BookingCode,
    string BookingStatus,
    bool CanEdit,
    int TotalSeats,
    int LoadedCount,
    int CompleteCount,
    int MissingCount,
    IReadOnlyList<PassengerResponse> Passengers,
    /// <summary>
    /// Los archivados de esta reserva. Van aparte y no mezclados en <see cref="Passengers"/>
    /// porque no ocupan cupo — pero tienen que llegar al admin para poder reactivarlos.
    /// </summary>
    IReadOnlyList<PassengerResponse> ArchivedPassengers
);

public sealed record CreatePassengerRequest(
    string FullName,
    string? Nationality = null,
    string? DocumentType = null,
    string? DocumentNumber = null,
    DateOnly? BirthDate = null,
    string? PickupLocation = null,
    string? DietaryRestrictions = null,
    string? MedicalNotes = null,
    string? EmergencyContactName = null,
    string? EmergencyContactPhone = null
);

public sealed record UpdatePassengerRequest(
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
);
