using Operations.Domain.Entities;

namespace Operations.Application.Incidents.Dtos;

public static class IncidentResponseMapper
{
    public static IncidentResponse ToResponse(this Incident entity) =>
        new(
            entity.Id,
            entity.BookingId,
            entity.Booking.Code,
            entity.DepartureId,
            entity.PassengerId,
            entity.Passenger?.FullName,
            entity.IncidentType.ToString(),
            entity.Description,
            entity.IncidentDate,
            entity.Status,
            entity.ActionTaken,
            entity.IncidentCost,
            entity.Currency,
            entity.ResponsiblePerson,
            entity.CreatedAt,
            entity.UpdatedAt
        );
}
