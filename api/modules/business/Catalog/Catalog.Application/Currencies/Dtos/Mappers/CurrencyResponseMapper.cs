using Catalog.Domain.Entities;

namespace Catalog.Application.Currencies.Dtos;

public static class CurrencyResponseMapper
{
    public static CurrencyResponse ToResponse(this Currency entity) =>
        new(
            entity.Id,
            entity.Code,
            null,
            entity.OfficialName,
            entity.Symbol,
            entity.NumericCode,
            entity.MinorUnitDigits,
            entity.IsoStatus.ToString(),
            entity.Classification.ToString(),
            entity.IsSalesEnabled,
            entity.NeedsReview,
            entity.LastSyncedAt,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt,
            entity.DeletedAt
        );

    public static CurrencyResponse WithText(this CurrencyResponse response, string? name) =>
        response with
        {
            Name = name,
        };
}
