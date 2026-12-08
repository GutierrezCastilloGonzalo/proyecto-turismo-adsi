using Operations.Domain.Enums;

namespace Operations.Application.Incidents.Dtos;

public sealed record CreateIncidentRequest(
    Guid BookingId,
    Guid? DepartureId,
    Guid? PassengerId,
    IncidentType IncidentType,
    string Description,
    decimal? IncidentCost,
    string? Currency,
    string? ResponsiblePerson
);

public sealed record UpdateIncidentStatusRequest(
    string Status,
    string? ActionTaken,
    decimal? IncidentCost,
    string? Currency
);
