namespace Catalog.Application.Currencies.Dtos;

public sealed record CreateCurrencyRequest(string Code, string Name, string Symbol);

public sealed record UpdateCurrencyRequest(string Name, string Symbol);

public sealed record SetCurrencySalesEnabledRequest(bool IsSalesEnabled);
