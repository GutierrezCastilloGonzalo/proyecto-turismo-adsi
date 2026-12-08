namespace Sales.Application.Bookings.Services.Dtos;

public sealed record BookingServiceResponse(
    Guid Id,
    Guid BookingId,
    Guid? BookingItemId,
    Guid? ServiceId,
    string ServiceName,
    bool IsIncluded,
    string? Notes,
    int SortOrder,
    bool IsEdited,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public sealed record CreateBookingServiceRequest(
    string ServiceName,
    bool IsIncluded,
    string? Notes = null,
    Guid? ServiceId = null,
    Guid? BookingItemId = null
);

public sealed record UpdateBookingServiceRequest(
    string ServiceName,
    bool IsIncluded,
    string? Notes = null
);

public sealed record ReorderBookingServicesRequest(IReadOnlyList<Guid> OrderedIds);
