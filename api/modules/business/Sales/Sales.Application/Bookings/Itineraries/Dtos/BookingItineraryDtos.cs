namespace Sales.Application.Bookings.Itineraries.Dtos;

using Sales.Application.BookingItems.Dtos;

/// <summary>
/// El par (LineTotal, PerPaxShare) viaja siempre junto: LineTotal es lo pagado al
/// proveedor; PerPaxShare lo que aporta al precio por pasajero. PaxBasis es el divisor
/// usado (pax de la línea en venta); null = sin reparto calculado.
/// </summary>
public sealed record BookingItineraryCostResponse(
    Guid Id,
    Guid BookingItineraryId,
    Guid ServiceId,
    string? ServiceName,
    Guid? SupplierId,
    string? SupplierName,
    string BillingUnit,
    decimal Quantity,
    decimal? UnitPrice,
    decimal LineTotal,
    decimal? PerPaxShare,
    int? PaxBasis,
    Guid? CurrencyId,
    string? CurrencyCode,
    Guid? SourceItineraryCostId,
    decimal? ConvertedAmount = null,
    string? ConvertedCurrencyCode = null
);

/// <summary>
/// Un día del paquete con sus costos. <c>BookingItemId</c>/<c>TourName</c> nulos = día agregado
/// a mano. <c>IsEdited</c> avisa que difiere de la plantilla. <c>MissingTranslations</c> avisa
/// qué textos no existen en el idioma de la venta (sólo lectura, no cambia el snapshot).
/// </summary>
public sealed record BookingItineraryResponse(
    Guid Id,
    Guid BookingId,
    Guid? BookingItemId,
    string? TourName,
    int DayNumber,
    string Title,
    string? Description,
    Guid? SourceItineraryId,
    bool IsEdited,
    IReadOnlyList<BookingItineraryCostResponse> Costs,
    IReadOnlyList<MissingTranslation> MissingTranslations,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public sealed record CreateBookingItineraryRequest(string Title, string? Description);

public sealed record UpdateBookingItineraryRequest(string Title, string? Description);

/// <summary>Todos los ids de días de la reserva, en el orden deseado.</summary>
public sealed record ReorderBookingItinerariesRequest(IReadOnlyList<Guid> OrderedIds);

public sealed record CreateBookingItineraryCostRequest(
    Guid ServiceId,
    Guid? SupplierId,
    string BillingUnit,
    decimal Quantity,
    decimal? UnitPrice,
    Guid? CurrencyId
);

public sealed record UpdateBookingItineraryCostRequest(
    Guid ServiceId,
    Guid? SupplierId,
    string BillingUnit,
    decimal Quantity,
    decimal? UnitPrice,
    Guid? CurrencyId
);
