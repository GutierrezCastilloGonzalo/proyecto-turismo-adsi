namespace Pricing.Application.ExchangeRates.Dtos;

public sealed record ExchangeRateResponse(
    Guid Id,
    DateOnly RateDate,
    Guid BaseCurrencyId,
    string BaseCurrency,
    string? BaseCurrencyName,
    string? BaseCurrencySymbol,
    Guid TargetCurrencyId,
    string TargetCurrency,
    string? TargetCurrencyName,
    string? TargetCurrencySymbol,
    decimal BuyRate,
    decimal SellRate,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    DateTimeOffset? DeletedAt
);

public sealed record MessageResponse(string Message);
