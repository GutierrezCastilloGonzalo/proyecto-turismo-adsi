using Suppliers.Domain.Entities;

namespace Suppliers.Application.ItineraryCosts.Dtos;

public static class ItineraryCostResponseMapper
{
    /// <summary>Requiere Currency y Supplier.Person cargados (ver ItineraryCostRepository.ApplyIncludes).</summary>
    public static ItineraryCostResponse ToResponse(this ItineraryCost entity) =>
        new(
            entity.Id,
            entity.ItineraryId,
            entity.ServiceId,
            null,
            entity.SupplierId,
            entity.Supplier?.Person?.DisplayName,
            entity.BillingUnit,
            entity.Quantity,
            entity.UnitPrice,
            entity.LineTotal,
            null,
            null,
            entity.CurrencyId,
            entity.Currency?.Code,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt,
            entity.DeletedAt
        );

    public static ItineraryCostResponse WithServiceName(
        this ItineraryCostResponse response,
        string? serviceName
    ) => response with { ServiceName = serviceName };
}
