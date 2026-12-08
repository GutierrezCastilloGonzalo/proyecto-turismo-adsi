using Pricing.Domain.Entities;

namespace Pricing.Application.Variants.Dtos;

public static class VariantMappers
{
    public static VariantAttributeResponse ToResponse(
        this VariantAttribute entity,
        string? name = null
    ) => new(entity.Id, entity.Code, name, entity.IsActive, entity.CreatedAt, entity.UpdatedAt);

    public static VariantAttributeValueResponse ToResponse(
        this VariantAttributeValue entity,
        string? name = null
    ) =>
        new(
            entity.Id,
            entity.VariantAttributeId,
            entity.Code,
            name,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt
        );

    public static TourTariffResponse ToResponse(this TourTariff entity, string currencyCode) =>
        new(
            entity.Id,
            entity.TourId,
            entity.BasePrice,
            entity.CurrencyId,
            currencyCode,
            entity.BasePriceSource,
            entity.CalculatedBasePrice,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt
        );

    /// <summary>Requiere que venga cargada la navegación <c>VariantAttributeValue</c>.</summary>
    public static TourAttributeValueResponse ToResponse(
        this TourAttributeValue entity,
        string? valueName = null
    ) => entity.ToResponse(entity.VariantAttributeValue.Code, valueName);

    public static TourAttributeValueResponse ToResponse(
        this TourAttributeValue entity,
        string valueCode,
        string? valueName
    ) =>
        new(
            entity.Id,
            entity.TourAttributeLineId,
            entity.VariantAttributeValueId,
            valueCode,
            valueName,
            entity.PriceExtra,
            entity.IsActive
        );

    public static TourAttributeLineResponse ToResponse(
        this TourAttributeLine entity,
        string attributeCode,
        string? attributeName,
        IReadOnlyList<TourAttributeValueResponse> values
    ) =>
        new(
            entity.Id,
            entity.TourId,
            entity.VariantAttributeId,
            attributeCode,
            attributeName,
            entity.CreationMode.ToString(),
            entity.SortOrder,
            entity.IsActive,
            values
        );

    public static VariantPriceTierResponse ToResponse(this VariantPriceTier entity) =>
        new(
            entity.Id,
            entity.TourVariantId,
            entity.MinPax,
            entity.MaxPax,
            entity.PricePerPax,
            entity.IsActive
        );

    public static TourVariantResponse ToResponse(
        this TourVariant entity,
        IReadOnlyList<Guid> tourAttributeValueIds,
        string label,
        IReadOnlyList<VariantPriceTierResponse> tiers
    ) =>
        new(
            entity.Id,
            entity.TourId,
            entity.CombinationSignature,
            tourAttributeValueIds,
            label,
            tiers,
            entity.IsActive,
            entity.CreatedAt
        );
}
