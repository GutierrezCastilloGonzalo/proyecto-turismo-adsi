using Suppliers.Domain.Entities;

namespace Suppliers.Application.SupplierServices.Dtos;

public static class SupplierServiceResponseMapper
{
    public static SupplierServiceResponse ToResponse(this SupplierService entity) =>
        new(
            entity.SupplierId,
            entity.ServiceId,
            null,
            entity.Supplier?.Person?.DisplayName,
            entity.Supplier?.Category?.Name,
            entity.Supplier?.Category?.ColorHex,
            entity.NetCost,
            entity.CurrencyId,
            entity.Currency?.Code
                ?? throw new InvalidOperationException("La moneda no está cargada."),
            entity.CreatedAt,
            entity.UpdatedAt
        );

    public static SupplierServiceResponse WithServiceName(
        this SupplierServiceResponse response,
        string? serviceName
    ) => response with { ServiceName = serviceName };

    public static SupplierServiceResponse WithSupplierDetails(
        this SupplierServiceResponse response,
        string? supplierName,
        string? categoryName,
        string? colorHex
    ) =>
        response with
        {
            SupplierName = supplierName,
            CategoryName = categoryName,
            ColorHex = colorHex,
        };
}
