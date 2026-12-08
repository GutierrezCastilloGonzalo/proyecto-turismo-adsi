using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Pricing.Domain.Entities;

/// <summary>
/// Valor habilitado para un tour dentro de una <see cref="TourAttributeLine"/>, con lo que suma o
/// resta al precio base.
/// </summary>
public sealed class TourAttributeValue : AggregateRoot
{
    public Guid TourAttributeLineId { get; private set; }
    public TourAttributeLine TourAttributeLine { get; private set; } = null!;

    public Guid VariantAttributeValueId { get; private set; }
    public VariantAttributeValue VariantAttributeValue { get; private set; } = null!;

    /// <summary>
    /// Delta <b>por pasajero</b> sobre <see cref="TourTariff.BasePrice"/>, en la moneda del
    /// tarifario. Admite negativos a propósito: "estudiante −10" es un caso real y es la razón por
    /// la que esto no reutiliza un extra de tour, que exige importes no negativos.
    /// </summary>
    public decimal PriceExtra { get; private set; }

    private TourAttributeValue() { }

    public TourAttributeValue(
        Guid tourAttributeLineId,
        Guid variantAttributeValueId,
        decimal priceExtra = 0
    )
    {
        DomainException.ThrowIf(
            tourAttributeLineId == Guid.Empty,
            "La línea de atributo es obligatoria."
        );
        DomainException.ThrowIf(
            variantAttributeValueId == Guid.Empty,
            "El valor del atributo es obligatorio."
        );

        TourAttributeLineId = tourAttributeLineId;
        VariantAttributeValueId = variantAttributeValueId;
        PriceExtra = priceExtra;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdatePriceExtra(decimal priceExtra)
    {
        PriceExtra = priceExtra;
        TouchUpdatedAt();
    }

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();
}
