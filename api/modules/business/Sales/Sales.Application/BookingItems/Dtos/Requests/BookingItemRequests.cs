namespace Sales.Application.BookingItems.Dtos;

/// <summary>
/// Una línea es una variante de un tour: se manda el tour y la combinación elegida (no un id de
/// variante), porque la variante puede no existir todavía y se materializa al vender.
/// <c>Quantity</c> es el número de pasajeros.
/// </summary>
public sealed record AddBookingItemRequest(
    Guid TourId,
    IReadOnlyList<Guid>? TourAttributeValueIds,
    /// <summary>
    /// Valores de ejes marcados como <c>Never</c> en el tarifario (dieta, punto de recojo). No
    /// cambian el precio ni la variante: viajan como dato de la línea para operaciones.
    /// </summary>
    IReadOnlyList<Guid>? OptionalValueIds,
    int Quantity
);

public sealed record UpdateBookingItemRequest(int Quantity);

public sealed record OptionalLabelRequest(Guid TourAttributeValueId, string Label);

/// <summary>Todo null = no tocar; al menos un campo con valor es obligatorio.</summary>
public sealed record UpdateBookingItemTextsRequest(
    string? TourName,
    string? VariantLabel,
    IReadOnlyList<OptionalLabelRequest>? OptionalLabels
);

/// <summary>Nota de personalización o desmarcado manual. Sin nota y sin desmarcar → 400.</summary>
public sealed record UpdateBookingItemCustomizationRequest(string? Note, bool Clear);

/// <summary>Costos del paquete a retirar (por Id). La UI preselecciona los del servicio.</summary>
public sealed record RemoveBookingItemCostsRequest(IReadOnlyList<Guid> CostIds);
