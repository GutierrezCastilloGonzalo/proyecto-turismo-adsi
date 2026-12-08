using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Pricing.Domain.Entities;

/// <summary>
/// Tramo por volumen de una variante: precio <b>por pasajero</b> cuando el grupo cae dentro de
/// [MinPax, MaxPax]. Existe porque el precio por pax de un tour no es separable por atributo —
/// un privado para 2 personas no cuesta lo mismo por cabeza que para 8, y esa diferencia no se
/// puede expresar como un delta del valor "privado". Si una variante no declara tramos, su precio
/// sale de base + extras.
/// </summary>
public sealed class VariantPriceTier : AggregateRoot
{
    public Guid TourVariantId { get; private set; }
    public TourVariant TourVariant { get; private set; } = null!;

    public int MinPax { get; private set; }
    public int MaxPax { get; private set; }

    /// <summary>Precio por pasajero dentro del tramo, en la moneda del tarifario del tour.</summary>
    public decimal PricePerPax { get; private set; }

    private VariantPriceTier() { }

    public VariantPriceTier(Guid tourVariantId, int minPax, int maxPax, decimal pricePerPax)
    {
        DomainException.ThrowIf(tourVariantId == Guid.Empty, "La variante es obligatoria.");
        Validate(minPax, maxPax, pricePerPax);

        TourVariantId = tourVariantId;
        MinPax = minPax;
        MaxPax = maxPax;
        PricePerPax = pricePerPax;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Update(int minPax, int maxPax, decimal pricePerPax)
    {
        Validate(minPax, maxPax, pricePerPax);

        MinPax = minPax;
        MaxPax = maxPax;
        PricePerPax = pricePerPax;
        TouchUpdatedAt();
    }

    public bool Covers(int paxCount) => paxCount >= MinPax && paxCount <= MaxPax;

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();

    private static void Validate(int minPax, int maxPax, decimal pricePerPax)
    {
        DomainException.ThrowIf(minPax <= 0, "El mínimo de pasajeros debe ser mayor a 0.");
        DomainException.ThrowIf(
            maxPax < minPax,
            "El máximo de pasajeros no puede ser menor al mínimo."
        );
        DomainException.ThrowIf(pricePerPax < 0, "El precio por pasajero no puede ser negativo.");
    }
}
