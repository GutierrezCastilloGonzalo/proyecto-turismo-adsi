namespace Pricing.Infrastructure.ExchangeRates.Sync;

/// <summary>
/// ApiKey es opcional a propósito: sin ella, <see cref="ExchangeRateApiSource"/> usa el espejo
/// gratuito sin autenticación (sólo cotización de hoy). Con una key de un plan pago, habilita el
/// endpoint histórico por día. No usar <c>[Required]</c> acá — a diferencia de
/// <c>StorageSettings</c>, esta fuente debe poder arrancar sin configuración.
/// </summary>
public sealed class ExchangeRateApiSettings
{
    public const string SectionName = "ExchangeRateApi";

    public string? ApiKey { get; set; }
}
