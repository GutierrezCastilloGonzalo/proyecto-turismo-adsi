namespace Suppliers.Application.SupplierServices.Dtos;

public sealed record CreateSupplierServiceRequest(Guid ServiceId, decimal NetCost, Guid CurrencyId);

public sealed record UpdateSupplierServiceRequest(decimal NetCost, Guid CurrencyId);

public sealed record SupplierServiceResponse(
    Guid SupplierId,
    Guid ServiceId,
    string? ServiceName,
    string? SupplierName,
    string? CategoryName,
    string? ColorHex,
    decimal NetCost,
    Guid CurrencyId,
    string Currency,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);

public sealed record MessageResponse(string Message);
