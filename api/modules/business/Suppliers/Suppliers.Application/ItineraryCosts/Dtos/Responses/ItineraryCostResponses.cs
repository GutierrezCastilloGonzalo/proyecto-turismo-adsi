namespace Suppliers.Application.ItineraryCosts.Dtos;

/// <summary>
/// ServiceName es nullable a propósito: se resuelve contra i18n.entity_translations en
/// AdminLocale ('es'), igual que en SupplierService. SupplierName sale de
/// Supplier.Person.DisplayName cuando hay proveedor sugerido.
///
/// El par (LineTotal, PerPaxShare) viaja siempre junto: LineTotal es lo pagado al
/// proveedor; PerPaxShare lo que aporta al precio. En plantilla no hay pax todavía,
/// así que PerPaxShare y PaxBasis son null (no se inventa reparto).
/// </summary>
public sealed record ItineraryCostResponse(
    Guid Id,
    Guid ItineraryId,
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
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    DateTimeOffset? DeletedAt
);

public sealed record MessageResponse(string Message);
