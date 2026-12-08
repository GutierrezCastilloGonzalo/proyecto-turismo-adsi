namespace Sales.Application.Bookings.Dtos;

public sealed record BookingItineraryDocumentModel(
    Guid BookingId,
    string Code,
    string Title,
    string Status,
    string EffectiveLocale,
    DateOnly? TravelDate,
    int PaxCount,
    BookingCustomerSummary Customer,
    BookingSellerSummary Seller,
    IReadOnlyList<BookingItemSummary> ContractedItems,
    IReadOnlyList<BookingItineraryDayModel> Days,
    IReadOnlyList<string> Inclusions,
    IReadOnlyList<string> Exclusions,
    IReadOnlyList<BookingPassengerSummary> Passengers,
    IReadOnlyList<string> Guidelines,
    string Currency = "USD",
    decimal TotalAmount = 0,
    byte[]? HeroImageBytes = null,
    IReadOnlyList<byte[]>? CircleImages = null
);

public sealed record BookingCustomerSummary(
    string FullName,
    string? Email,
    string? Phone,
    string? DocumentNumber
);

public sealed record BookingSellerSummary(string FullName, string? Email, string? Phone);

public sealed record BookingItemSummary(
    string TourName,
    string? VariantLabel,
    int Quantity,
    decimal UnitPrice = 0,
    decimal TotalPrice = 0
);

public sealed record BookingItineraryDayModel(
    int DayNumber,
    string Title,
    string? Description,
    byte[]? MainImageBytes = null,
    IReadOnlyList<byte[]>? Images = null
);

public sealed record BookingPassengerSummary(
    string FullName,
    string? DocumentType,
    string? DocumentNumber,
    string? Nationality,
    string? DietaryRestrictions,
    string? SpecialNotes
);
