namespace Pricing.Application.ExchangeRates.Sync;

/// <summary>
/// Clave del lock distribuido del sync de tipo de cambio, normalizada a mayúsculas
/// para que <c>USD/pen</c> y <c>USD/PEN</c> compitan por el mismo lock.
/// </summary>
public static class ExchangeRateSyncLockKeys
{
    public static string For(string baseCurrencyCode, string targetCurrencyCode) =>
        $"exchange-rate-sync:{baseCurrencyCode.ToUpperInvariant()}:{targetCurrencyCode.ToUpperInvariant()}";
}
