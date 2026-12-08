namespace Pricing.Application.ExchangeRates.Dtos;

public sealed record CreateExchangeRateRequest(
    DateOnly RateDate,
    Guid BaseCurrencyId,
    Guid TargetCurrencyId,
    decimal BuyRate,
    decimal SellRate
);

public sealed record UpdateExchangeRateRequest(decimal BuyRate, decimal SellRate);
