using Catalog.Domain.Entities;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Pricing.Domain.Entities;

/// <summary>
/// Registro histórico de tipo de cambio diario entre un par de monedas oficiales del catálogo.
/// </summary>
public sealed class ExchangeRate : BaseEntity
{
    public DateOnly RateDate { get; private set; }
    public Guid BaseCurrencyId { get; private set; }
    public Currency? BaseCurrency { get; private set; }

    public Guid TargetCurrencyId { get; private set; }
    public Currency? TargetCurrency { get; private set; }

    public decimal BuyRate { get; private set; }
    public decimal SellRate { get; private set; }

    private ExchangeRate() { }

    public ExchangeRate(
        DateOnly rateDate,
        Guid baseCurrencyId,
        Guid targetCurrencyId,
        decimal buyRate,
        decimal sellRate,
        Guid? id = null
    )
    {
        DomainException.ThrowIf(
            baseCurrencyId == Guid.Empty,
            "La moneda base es obligatoria.",
            "Moneda inválida"
        );

        DomainException.ThrowIf(
            targetCurrencyId == Guid.Empty,
            "La moneda destino es obligatoria.",
            "Moneda inválida"
        );

        DomainException.ThrowIf(
            baseCurrencyId == targetCurrencyId,
            "La moneda base y la moneda destino no pueden ser iguales.",
            "Monedas idénticas"
        );

        ValidateRates(buyRate, sellRate);

        Id = id ?? Guid.NewGuid();
        RateDate = rateDate;
        BaseCurrencyId = baseCurrencyId;
        TargetCurrencyId = targetCurrencyId;
        BuyRate = buyRate;
        SellRate = sellRate;
        CreatedAt = DateTimeOffset.UtcNow;
        IsActive = true;
    }

    public void Update(decimal buyRate, decimal sellRate)
    {
        ValidateRates(buyRate, sellRate);
        BuyRate = buyRate;
        SellRate = sellRate;
        TouchUpdatedAt();
    }

    public void Deactivate()
    {
        SoftDelete();
        TouchUpdatedAt();
    }

    public void Activate()
    {
        Restore();
        TouchUpdatedAt();
    }

    private static void ValidateRates(decimal buyRate, decimal sellRate)
    {
        if (buyRate <= 0)
            throw new DomainException(
                "El tipo de cambio de compra debe ser mayor a 0.",
                title: "Tipo de cambio inválido"
            );

        if (sellRate <= 0)
            throw new DomainException(
                "El tipo de cambio de venta debe ser mayor a 0.",
                title: "Tipo de cambio inválido"
            );
    }
}
