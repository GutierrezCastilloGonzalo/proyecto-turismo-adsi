using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Sales.Domain.Entities;

/// <summary>
/// Dato elegido al reservar que <b>no</b> genera variante: los ejes que el tarifario marca como
/// <see cref="Pricing.Domain.Enums.VariantCreationMode.Never"/> (restricción alimentaria, punto de
/// recojo). No cambian el precio ni el cupo, pero operaciones necesita saberlos, así que viajan
/// como dato de la línea en vez de multiplicar las combinaciones.
/// </summary>
public sealed class BookingItemValue : BaseEntity
{
    public Guid BookingItemId { get; private set; }
    public BookingItem BookingItem { get; private set; } = null!;

    public Guid TourAttributeValueId { get; private set; }
    public Pricing.Domain.Entities.TourAttributeValue TourAttributeValue { get; private set; } =
        null!;

    /// <summary>
    /// Desnormalizado desde la línea del atributo, para poder poner único (línea, eje): sin él
    /// nada impediría elegir "vegano" y "celíaco" a la vez en el mismo eje.
    /// </summary>
    public Guid VariantAttributeId { get; private set; }

    /// <summary>
    /// Etiqueta congelada ("VEGAN"), por la misma razón que <see cref="BookingItem.VariantLabel"/>:
    /// el valor se puede renombrar o archivar después y la reserva tiene que seguir siendo legible.
    /// </summary>
    public string ValueLabel { get; private set; } = null!;

    private BookingItemValue() { }

    public BookingItemValue(
        Guid bookingItemId,
        Guid tourAttributeValueId,
        Guid variantAttributeId,
        string valueLabel
    )
    {
        DomainException.ThrowIf(bookingItemId == Guid.Empty, "La línea es obligatoria.");
        DomainException.ThrowIf(
            tourAttributeValueId == Guid.Empty,
            "El valor elegido es obligatorio."
        );
        DomainException.ThrowIf(variantAttributeId == Guid.Empty, "El eje es obligatorio.");
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(valueLabel),
            "La etiqueta del valor es obligatoria."
        );

        BookingItemId = bookingItemId;
        TourAttributeValueId = tourAttributeValueId;
        VariantAttributeId = variantAttributeId;
        ValueLabel = valueLabel.Trim();
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Reescribe la etiqueta congelada (no toca el tarifario).</summary>
    public void Rename(string valueLabel)
    {
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(valueLabel),
            "La etiqueta del valor es obligatoria."
        );
        ValueLabel = valueLabel.Trim();
        TouchUpdatedAt();
    }
}
