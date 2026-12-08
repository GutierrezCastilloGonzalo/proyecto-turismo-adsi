namespace Pricing.Application.Variants.Dtos;

// ── Catálogo global de ejes y valores ────────────────────────────────────────

// El `code` es la clave estable que usa el sistema; el `name` es lo que ve el asesor y vive en
// i18n.entity_translations, como el resto de catálogos. Por eso los comandos reciben ambos.

public sealed record CreateVariantAttributeRequest(string Code, string Name);

public sealed record UpdateVariantAttributeRequest(string Code, string Name);

public sealed record VariantAttributeResponse(
    Guid Id,
    string Code,
    string? Name,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public sealed record CreateVariantAttributeValueRequest(string Code, string Name);

public sealed record UpdateVariantAttributeValueRequest(string Code, string Name);

public sealed record VariantAttributeValueResponse(
    Guid Id,
    Guid VariantAttributeId,
    string Code,
    string? Name,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

// ── Tarifario del tour ───────────────────────────────────────────────────────

public sealed record UpsertTourTariffRequest(
    decimal BasePrice,
    Guid CurrencyId,
    string BasePriceSource = "Manual",
    decimal? CalculatedBasePrice = null
);

/// <summary>
/// Copia el tarifario de otro tour con un ajuste porcentual opcional sobre todos los importes
/// (precio base, extras de cada valor y tramos).
/// </summary>
public sealed record CopyTourTariffRequest(Guid SourceTourId, decimal PercentageAdjustment = 0);

public sealed record TourTariffResponse(
    Guid Id,
    Guid TourId,
    decimal BasePrice,
    Guid CurrencyId,
    string Currency,
    string BasePriceSource,
    decimal? CalculatedBasePrice,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

// ── Sugerencia de precio base a partir de costos de itinerario ─────────────

/// <summary>
/// Línea de la sugerencia: la compra (BillingUnit × Quantity × UnitPrice = LineTotal en
/// SourceAmount de referencia) y su aporte convertido. PER_PERSON aporta su precio
/// unitario; el resto aporta su total con divisor 1 y <c>IsProratedAtSale = true</c>
/// ("se divide entre pasajeros al vender"). El par (total, aporte) viaja siempre junto.
/// </summary>
public sealed record TourTariffBasePriceLineResponse(
    Guid ItineraryCostId,
    Guid ItineraryId,
    int DayNumber,
    string BillingUnit,
    decimal Quantity,
    decimal? UnitPrice,
    decimal LineTotal,
    string SourceCurrencyCode,
    decimal? ConvertedAmount,
    decimal? ExchangeRateUsed,
    DateOnly? RateDate,
    bool IsProratedAtSale,
    /// <summary>Qué se cobra (nombre del servicio en el idioma del admin).</summary>
    string? ServiceName,
    /// <summary>Quién lo cobra.</summary>
    string? SupplierName,
    /// <summary>
    /// Tasa guardada usada en la conversión: 1 <see cref="QuotedBaseCurrencyCode"/> =
    /// <see cref="QuotedRate"/> <see cref="QuotedTargetCurrencyCode"/>. Sin redondeo por inversión.
    /// </summary>
    decimal? QuotedRate,
    string? QuotedBaseCurrencyCode,
    string? QuotedTargetCurrencyCode
);

public sealed record TourTariffMissingConversionResponse(
    Guid SourceCurrencyId,
    string SourceCurrencyCode,
    Guid TargetCurrencyId,
    string TargetCurrencyCode
);

/// <summary>
/// Costo de itinerario que no entra a la suma: sólo FREE (sin monto que convertir).
/// Se muestra igual para que no parezca que el costo "desapareció".
/// </summary>
public sealed record TourTariffExcludedLineResponse(
    Guid ItineraryCostId,
    Guid ItineraryId,
    int DayNumber,
    string BillingUnit,
    decimal? SourceAmount,
    string? SourceCurrencyCode,
    decimal? ConvertedAmount,
    decimal? ExchangeRateUsed,
    DateOnly? RateDate
);

public sealed record TourTariffBasePriceSuggestionResponse(
    Guid TargetCurrencyId,
    string TargetCurrencyCode,
    DateOnly AsOfDate,
    IReadOnlyList<TourTariffBasePriceLineResponse> Lines,
    IReadOnlyList<TourTariffExcludedLineResponse> ExcludedLines,
    IReadOnlyList<TourTariffMissingConversionResponse> MissingConversions,
    decimal Total,
    decimal PerPaxTotal,
    decimal GroupTotal,
    bool CanCalculate
);

// ── Configuración de ejes por tour ───────────────────────────────────────────

public sealed record AddTourAttributeLineRequest(
    Guid VariantAttributeId,
    string CreationMode = "Dynamic",
    int SortOrder = 0
);

public sealed record UpdateTourAttributeLineRequest(string CreationMode, int SortOrder);

public sealed record EnableTourAttributeValueRequest(
    Guid VariantAttributeValueId,
    decimal PriceExtra = 0
);

public sealed record UpdateTourAttributeValuePriceRequest(decimal PriceExtra);

public sealed record TourAttributeValueResponse(
    Guid Id,
    Guid TourAttributeLineId,
    Guid VariantAttributeValueId,
    string ValueCode,
    string? ValueName,
    decimal PriceExtra,
    bool IsActive
);

public sealed record TourAttributeLineResponse(
    Guid Id,
    Guid TourId,
    Guid VariantAttributeId,
    string AttributeCode,
    string? AttributeName,
    string CreationMode,
    int SortOrder,
    bool IsActive,
    IReadOnlyList<TourAttributeValueResponse> Values
);

// ── Variantes y tramos ───────────────────────────────────────────────────────

public sealed record CreateTourVariantRequest(IReadOnlyList<Guid> TourAttributeValueIds);

public sealed record CreateVariantPriceTierRequest(int MinPax, int MaxPax, decimal PricePerPax);

public sealed record UpdateVariantPriceTierRequest(int MinPax, int MaxPax, decimal PricePerPax);

public sealed record VariantPriceTierResponse(
    Guid Id,
    Guid TourVariantId,
    int MinPax,
    int MaxPax,
    decimal PricePerPax,
    bool IsActive
);

public sealed record TourVariantResponse(
    Guid Id,
    Guid TourId,
    string CombinationSignature,
    IReadOnlyList<Guid> TourAttributeValueIds,
    /// <summary>
    /// Combinación legible ("Privado · Adulto"), armada acá y no en el cliente: una variante puede
    /// referenciar valores de un eje ya archivado, que no vienen en la configuración actual del
    /// tour y dejarían la fila en blanco si el frontend tuviera que cruzarlos.
    /// </summary>
    string Label,
    IReadOnlyList<VariantPriceTierResponse> Tiers,
    bool IsActive,
    DateTimeOffset CreatedAt
);

// ── Cotización ───────────────────────────────────────────────────────────────

public sealed record CalculateVariantPriceRequest(
    IReadOnlyList<Guid> TourAttributeValueIds,
    int PaxCount = 1,
    int? GroupPaxCount = null
);

/// <summary>
/// <paramref name="TourVariantId"/> null = la combinación todavía no se vendió, así que el precio
/// sale de base + extras. <paramref name="FromTier"/> dice si mandó un tramo por volumen.
/// </summary>
public sealed record CalculatedVariantPriceResponse(
    Guid? TourVariantId,
    decimal PricePerPax,
    int PaxCount,
    decimal Total,
    Guid CurrencyId,
    string Currency,
    bool FromTier,
    decimal GroupProratePerPax = 0
);
