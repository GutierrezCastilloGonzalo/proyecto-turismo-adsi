using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Pricing.Domain.Entities;

/// <summary>
/// Un valor concreto dentro de una <see cref="TourVariant"/>.
/// </summary>
public sealed class TourVariantValue : BaseEntity
{
    public Guid TourVariantId { get; private set; }
    public TourVariant TourVariant { get; private set; } = null!;

    public Guid TourAttributeValueId { get; private set; }
    public TourAttributeValue TourAttributeValue { get; private set; } = null!;

    /// <summary>
    /// Desnormalizado desde la línea del atributo. Está acá solo para poder poner un único
    /// (variante, atributo): sin él nada impediría que una variante declare SHARED y PRIVATE a la
    /// vez, porque la unicidad por valor no alcanza para detectarlo.
    /// </summary>
    public Guid VariantAttributeId { get; private set; }
    public VariantAttribute VariantAttribute { get; private set; } = null!;

    private TourVariantValue() { }

    public TourVariantValue(Guid tourVariantId, Guid tourAttributeValueId, Guid variantAttributeId)
    {
        DomainException.ThrowIf(tourVariantId == Guid.Empty, "La variante es obligatoria.");
        DomainException.ThrowIf(
            tourAttributeValueId == Guid.Empty,
            "El valor del tour es obligatorio."
        );
        DomainException.ThrowIf(variantAttributeId == Guid.Empty, "El atributo es obligatorio.");

        TourVariantId = tourVariantId;
        TourAttributeValueId = tourAttributeValueId;
        VariantAttributeId = variantAttributeId;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }
}
