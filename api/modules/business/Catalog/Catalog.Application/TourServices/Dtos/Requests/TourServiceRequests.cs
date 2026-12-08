namespace Catalog.Application.TourServices.Dtos;

public sealed record TourServiceLinkRequest(
    Guid ServiceId,
    bool IsIncluded,
    int SortOrder = 0,
    bool IsOptional = false
);

public sealed record SetTourServicesRequest(IReadOnlyList<TourServiceLinkRequest> Services);
