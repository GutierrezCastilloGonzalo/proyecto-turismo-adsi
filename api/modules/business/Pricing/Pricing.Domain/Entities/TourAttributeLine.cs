using Pricing.Domain.Enums;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Pricing.Domain.Entities;

/// <summary>
/// Declara que un tour varía por cierto atributo, y cómo. Es lo que evita que todos los ejes
/// apliquen a todos los tours: un full day simplemente no tiene línea de acomodación, así que esa
/// pregunta nunca aparece en su tarifario ni en la cotización.
/// </summary>
public sealed class TourAttributeLine : AggregateRoot
{
    public Guid TourId { get; private set; }
    public Catalog.Domain.Entities.Tour Tour { get; private set; } = null!;

    public Guid VariantAttributeId { get; private set; }
    public VariantAttribute VariantAttribute { get; private set; } = null!;

    public VariantCreationMode CreationMode { get; private set; }
    public int SortOrder { get; private set; }

    private TourAttributeLine() { }

    public TourAttributeLine(
        Guid tourId,
        Guid variantAttributeId,
        VariantCreationMode creationMode = VariantCreationMode.Dynamic,
        int sortOrder = 0
    )
    {
        DomainException.ThrowIf(tourId == Guid.Empty, "El tour es obligatorio.");
        DomainException.ThrowIf(variantAttributeId == Guid.Empty, "El atributo es obligatorio.");

        TourId = tourId;
        VariantAttributeId = variantAttributeId;
        CreationMode = creationMode;
        SortOrder = sortOrder;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Update(VariantCreationMode creationMode, int sortOrder)
    {
        CreationMode = creationMode;
        SortOrder = sortOrder;
        TouchUpdatedAt();
    }

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();
}
