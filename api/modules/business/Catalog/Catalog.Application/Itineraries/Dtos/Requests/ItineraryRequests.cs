namespace Catalog.Application.Itineraries.Dtos;

public sealed record CreateItineraryRequest(int DayNumber, string Title, string? Description);

public sealed record UpdateItineraryRequest(int DayNumber, string Title, string? Description);
