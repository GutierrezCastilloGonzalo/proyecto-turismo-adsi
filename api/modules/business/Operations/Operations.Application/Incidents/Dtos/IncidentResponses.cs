namespace Operations.Application.Incidents.Dtos;

public sealed record IncidentResponse(
    Guid Id,
    Guid BookingId,
    string BookingCode,
    Guid? DepartureId,
    Guid? PassengerId,
    string? PassengerName,
    string IncidentType,
    string Description,
    DateTimeOffset IncidentDate,
    string Status,
    string? ActionTaken,
    decimal? IncidentCost,
    string Currency,
    string? ResponsiblePerson,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);
