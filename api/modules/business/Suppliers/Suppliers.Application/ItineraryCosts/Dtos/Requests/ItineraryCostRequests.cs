namespace Suppliers.Application.ItineraryCosts.Dtos;

public sealed record CreateItineraryCostRequest(
    Guid ServiceId,
    Guid? SupplierId,
    string BillingUnit,
    decimal Quantity,
    decimal? UnitPrice,
    Guid? CurrencyId
);

public sealed record UpdateItineraryCostRequest(
    Guid ServiceId,
    Guid? SupplierId,
    string BillingUnit,
    decimal Quantity,
    decimal? UnitPrice,
    Guid? CurrencyId
);
