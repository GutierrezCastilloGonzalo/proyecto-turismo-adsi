using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Sales.Domain.Entities;

/// <summary>
/// Línea de un paquete: una variante de un tour (con <see cref="Quantity"/> pasajeros). El tour va
/// explícito en la línea (<see cref="TourId"/>, <see cref="TourName"/>) porque el paquete puede
/// mezclar varios y el nombre se congela en el idioma de la cotización. El precio también se
/// congela (<see cref="LinePrice"/>): sólo la cantidad es editable después.
/// </summary>
public sealed class BookingItem : AggregateRoot
{
    public const int TourNameMaxLength = 200;
    public const int CustomizationNotesMaxLength = 1000;

    public Guid BookingId { get; private set; }
    public Booking Booking { get; private set; } = null!;

    public Guid TourId { get; private set; }
    public Catalog.Domain.Entities.Tour Tour { get; private set; } = null!;

    /// <summary>Nombre del tour tal como se cotizó, en el idioma de la reserva.</summary>
    public string TourName { get; private set; } = null!;

    public Guid? TourVariantId { get; private set; }
    public Pricing.Domain.Entities.TourVariant? TourVariant { get; private set; }

    /// <summary>
    /// Descripción de la combinación tal como se vendió ("Privado · Adulto"). Se congela porque
    /// los valores del tarifario se pueden renombrar o archivar después: sin esto, una reserva
    /// vieja dejaría de poder explicar qué fue lo que se vendió.
    /// </summary>
    public string? VariantLabel { get; private set; }

    public int Quantity { get; private set; }
    public decimal OriginalAmount { get; private set; }
    public string OriginalCurrency { get; private set; } = null!;
    public decimal UnitAmount { get; private set; }
    public decimal Subtotal { get; private set; }

    /// <summary>Tasa con la que se convirtió <see cref="OriginalAmount"/>; null si no hubo conversión.</summary>
    public decimal? ExchangeRateUsed { get; private set; }
    public DateOnly? RateDate { get; private set; }

    /// <summary>
    /// Posición del tour dentro del paquete. Define el orden de los días del itinerario del
    /// paquete y el del nombre autogenerado.
    /// </summary>
    public int SortOrder { get; private set; }

    /// <summary>
    /// Marca de modificado: cualquier edición del snapshot (textos, días, costos, incluidos) la
    /// enciende. Los reportes agrupan por este flag para no vender un tour modificado como el base.
    /// No se apaga sola; desmarcar es acción manual (<see cref="UnmarkCustomized"/>).
    /// </summary>
    public bool IsCustomized { get; private set; }

    /// <summary>Notas del asesor sobre la personalización ("sin tren a pedido del cliente").</summary>
    public string? CustomizationNotes { get; private set; }

    public bool IsTourLine => TourVariantId is not null;

    private BookingItem() { }

    private BookingItem(
        Guid bookingId,
        Guid tourId,
        string tourName,
        Guid? tourVariantId,
        string? variantLabel,
        int quantity,
        LinePrice price,
        int sortOrder
    )
    {
        DomainException.ThrowIf(bookingId == Guid.Empty, "La reserva es obligatoria.");
        DomainException.ThrowIf(tourId == Guid.Empty, "El tour es obligatorio.");
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(tourName),
            "El nombre del tour es obligatorio."
        );
        ValidateLineReference(tourVariantId);
        ValidateQuantity(quantity);
        price.Validate();
        DomainException.ThrowIf(sortOrder < 0, "El orden no puede ser negativo.");

        BookingId = bookingId;
        TourId = tourId;
        TourName = Truncate(tourName.Trim(), TourNameMaxLength);
        TourVariantId = tourVariantId;
        VariantLabel = string.IsNullOrWhiteSpace(variantLabel) ? null : variantLabel.Trim();
        Quantity = quantity;
        OriginalAmount = price.OriginalAmount;
        OriginalCurrency = price.OriginalCurrency.Trim().ToUpperInvariant();
        UnitAmount = price.UnitAmount;
        ExchangeRateUsed = price.ExchangeRateUsed;
        RateDate = price.RateDate;
        Subtotal = Math.Round(price.UnitAmount * quantity, 2);
        SortOrder = sortOrder;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary><paramref name="quantity"/> es el número de pasajeros: el precio unitario es por pax.</summary>
    public static BookingItem ForVariant(
        Guid bookingId,
        Guid tourId,
        string tourName,
        Guid tourVariantId,
        string variantLabel,
        int quantity,
        LinePrice price,
        int sortOrder
    ) => new(bookingId, tourId, tourName, tourVariantId, variantLabel, quantity, price, sortOrder);

    /// <summary>Solo la cantidad es editable — el monto unitario queda congelado desde el alta.</summary>
    public void UpdateQuantity(int quantity)
    {
        ValidateQuantity(quantity);
        Quantity = quantity;
        Subtotal = Math.Round(UnitAmount * quantity, 2);
        TouchUpdatedAt();
    }

    /// <summary>Recalcula el precio unitario de una línea hermana cuando cambian los pax totales del tour.</summary>
    public void UpdatePrice(LinePrice price)
    {
        price.Validate();
        OriginalAmount = price.OriginalAmount;
        OriginalCurrency = price.OriginalCurrency.Trim().ToUpperInvariant();
        UnitAmount = price.UnitAmount;
        ExchangeRateUsed = price.ExchangeRateUsed;
        RateDate = price.RateDate;
        Subtotal = Math.Round(price.UnitAmount * Quantity, 2);
        TouchUpdatedAt();
    }

    /// <summary>
    /// Edita los textos congelados del snapshot (no toca el tour base) y marca la línea como
    /// modificada. `null` = no tocar ese campo.
    /// </summary>
    public void SetTexts(string? tourName, string? variantLabel)
    {
        if (tourName is not null)
        {
            DomainException.ThrowIf(
                string.IsNullOrWhiteSpace(tourName),
                "El nombre del tour es obligatorio."
            );
            TourName = Truncate(tourName.Trim(), TourNameMaxLength);
        }
        if (variantLabel is not null)
            VariantLabel = string.IsNullOrWhiteSpace(variantLabel) ? null : variantLabel.Trim();
        if (tourName is not null || variantLabel is not null)
            MarkCustomized("textos editados");
        else
            TouchUpdatedAt();
    }

    /// <summary>
    /// Aplica un descuento al precio unitario congelado (p. ej. al retirar un incluido con
    /// recálculo) y marca la línea como modificada. El precio nunca baja de cero.
    /// </summary>
    public void ApplyRecalculation(decimal discountPerPax, string note)
    {
        DomainException.ThrowIf(discountPerPax < 0, "El descuento no puede ser negativo.");
        ApplyPriceAdjustment(-discountPerPax, note);
    }

    /// <summary>
    /// Aplica un ajuste (positivo o negativo) al precio unitario congelado por cambios en los costos
    /// operativos del paquete y marca la línea como modificada. El precio nunca baja de cero.
    /// </summary>
    public void ApplyPriceAdjustment(decimal deltaPerPax, string note)
    {
        UnitAmount = Math.Max(0, Math.Round(UnitAmount + deltaPerPax, 2));
        Subtotal = Math.Round(UnitAmount * Quantity, 2);
        MarkCustomized(note);
    }

    /// <summary>
    /// Restablece el precio unitario a la tarifa original convertida y quita las marcas de personalización.
    /// </summary>
    public void ResetToOriginalTariff()
    {
        UnitAmount = Math.Round(OriginalAmount * (ExchangeRateUsed ?? 1m), 2);
        Subtotal = Math.Round(UnitAmount * Quantity, 2);
        UnmarkCustomized();
    }

    public void SetSortOrder(int sortOrder)
    {
        DomainException.ThrowIf(sortOrder < 0, "El orden no puede ser negativo.");
        SortOrder = sortOrder;
        TouchUpdatedAt();
    }

    /// <summary>Marca la línea como modificada respecto a su origen, acumulando la nota.</summary>
    public void MarkCustomized(string? note)
    {
        IsCustomized = true;
        var trimmed = note?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            TouchUpdatedAt();
            return;
        }
        DomainException.ThrowIf(
            trimmed.Length > CustomizationNotesMaxLength,
            $"La nota no puede superar {CustomizationNotesMaxLength} caracteres."
        );
        CustomizationNotes = string.IsNullOrEmpty(CustomizationNotes)
            ? trimmed
            : $"{CustomizationNotes} | {trimmed}";
        TouchUpdatedAt();
    }

    /// <summary>Desmarca manualmente (el flag nunca se apaga solo).</summary>
    public void UnmarkCustomized()
    {
        IsCustomized = false;
        CustomizationNotes = null;
        TouchUpdatedAt();
    }

    private static string Truncate(string value, int max) =>
        value.Length <= max ? value : value[..max];

    private static void ValidateQuantity(int quantity) =>
        DomainException.ThrowIf(quantity <= 0, "La cantidad debe ser mayor a 0.");

    private static void ValidateLineReference(Guid? tourVariantId) =>
        DomainException.ThrowIf(
            tourVariantId is null,
            "La línea debe referenciar una variante del tour."
        );
}
