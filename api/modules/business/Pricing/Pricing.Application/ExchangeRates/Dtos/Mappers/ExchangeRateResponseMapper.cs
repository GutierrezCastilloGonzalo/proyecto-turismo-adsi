using Pricing.Domain.Entities;

namespace Pricing.Application.ExchangeRates.Dtos;

public static class ExchangeRateResponseMapper
{
    public static ExchangeRateResponse ToResponse(this ExchangeRate entity) =>
        new(
            entity.Id,
            entity.RateDate,
            entity.BaseCurrencyId,
            entity.BaseCurrency?.Code ?? string.Empty,
            entity.BaseCurrency?.OfficialName,
            entity.BaseCurrency?.Symbol,
            entity.TargetCurrencyId,
            entity.TargetCurrency?.Code ?? string.Empty,
            entity.TargetCurrency?.OfficialName,
            entity.TargetCurrency?.Symbol,
            entity.BuyRate,
            entity.SellRate,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt,
            entity.DeletedAt
        );
}
