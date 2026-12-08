namespace Catalog.Application.TourDestinations.Dtos;

public sealed record SetTourDestinationsRequest(IReadOnlyList<Guid> DestinationIds);
