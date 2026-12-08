namespace Sales.Application.BookingItems.Dtos;

using Sales.Application.Bookings.Dtos;

public sealed record PriceComponent(string Label, decimal AmountPerPax);

public sealed record PriceBreakdown(
    IReadOnlyList<PriceComponent> Components,
    decimal TotalPerPax,
    string Currency
);

public sealed record MissingTranslation(
    string EntityType,
    Guid EntityId,
    string Field,
    string Locale,
    string FallbackUsed
);

public sealed record BookingItemResponse(
    Guid Id,
    Guid BookingId,
    Guid TourId,
    /// <summary>Nombre del tour congelado en el idioma de la cotización.</summary>
    string TourName,
    Guid? TourVariantId,
    string? VariantLabel,
    int Quantity,
    decimal OriginalAmount,
    string OriginalCurrency,
    decimal UnitAmount,
    decimal Subtotal,
    /// <summary>Tasa y fecha con las que se convirtió al paquete; null si la moneda coincide.</summary>
    decimal? ExchangeRateUsed,
    DateOnly? RateDate,
    int SortOrder,
    /// <summary>Opciones elegidas de ejes que no generan variante (dieta, punto de recojo).</summary>
    IReadOnlyList<string> OptionalValues,
    DateTimeOffset CreatedAt,
    bool IsCustomized,
    string? CustomizationNotes,
    /// <summary>Explotado por pax (de dónde sale el precio). Null si aún no se calcula.</summary>
    PriceBreakdown? PriceBreakdown,
    /// <summary>Textos sin traducción en el idioma de venta (con fallback aplicado).</summary>
    IReadOnlyList<MissingTranslation> MissingTranslations,
    /// <summary>Avisos no bloqueantes (PAX excedido, ...).</summary>
    IReadOnlyList<BookingWarning> Warnings
);

public sealed record MessageResponse(string Message);
