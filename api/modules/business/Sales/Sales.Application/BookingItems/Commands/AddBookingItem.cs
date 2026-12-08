using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Pricing.Application.Shared.Services;
using Pricing.Application.Variants.Services;
using Sales.Application.BookingItems.Dtos;
using Sales.Application.Bookings;
using Sales.Application.Bookings.Dtos;
using Sales.Application.Bookings.Itineraries;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.BookingItems.Commands;

/// <summary>
/// Agrega una línea al paquete: una variante de un tour (tour + combinación elegida).
/// <paramref name="Quantity"/> es el número de pasajeros, porque el precio es por pax.
/// </summary>
public sealed record AddBookingItemCommand(
    Guid BookingId,
    Guid TourId,
    IReadOnlyList<Guid>? TourAttributeValueIds,
    IReadOnlyList<Guid>? OptionalValueIds,
    int Quantity
) : IRequest<BookingItemResponse>;

public sealed class AddBookingItemValidator : AbstractValidator<AddBookingItemCommand>
{
    public AddBookingItemValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.TourAttributeValueIds)
            .NotNull()
            .WithMessage("Falta la combinación de la variante.");
    }
}

public sealed class AddBookingItemHandler(
    IUnitOfWork uow,
    IValidator<AddBookingItemCommand> validator,
    IBookingRepository bookings,
    IBookingItemRepository bookingItems,
    IBookingItemValueRepository bookingItemValues,
    ITourRepository tours,
    IVariantPricingService pricing,
    ITourVariantProvisioner provisioner,
    ITourVariantCombinationResolver combinations,
    ICurrencyRepository currencies,
    ICurrencyConversionService currencyConversion,
    ILanguageRepository languages,
    SaleTextFreezer freezer,
    Bookings.Pricing.BookingPriceExplainer explainer,
    BookingItineraryCloner itineraryCloner,
    Bookings.Services.BookingServiceCloner serviceCloner,
    Bookings.Recommendations.BookingRecommendationCloner recommendationCloner
) : CommandHandler<AddBookingItemCommand, BookingItemResponse>(uow, validator)
{
    /// <summary>Clave del registro de traducibles; el nombre del valor vive ahí, no en pricing.</summary>
    private const string VariantAttributeValueEntityType = "VariantAttributeValue";
    private const string NameField = "name";

    protected override async Task<BookingItemResponse> Execute(
        AddBookingItemCommand request,
        CancellationToken ct
    )
    {
        var booking = await bookings.FindByIdAsync(request.BookingId, ct);
        if (booking is null)
            throw new NotFoundException($"Reserva con Id '{request.BookingId}' no encontrada.");
        if (!booking.CanEdit)
            throw new ConflictException(
                "Solo se pueden agregar líneas mientras la reserva esté en estado Cotización."
            );

        var existing = await bookingItems.ListByBookingIdAsync(booking.Id, ct);
        var existingTourItems = existing
            .Where(x => x.IsTourLine && x.TourId == request.TourId)
            .ToList();
        var totalTourPax = existingTourItems.Sum(x => x.Quantity) + request.Quantity;

        var entity = await BuildVariantLineAsync(
            request,
            booking,
            existing,
            request.TourId,
            totalTourPax,
            ct
        );

        bookingItems.Add(entity.Item);
        foreach (var value in entity.OptionalValues)
            bookingItemValues.Add(value);

        var missing = new List<MissingTranslation>(entity.Missing);

        // Solo la primera línea del tour clona días, servicios y recomendaciones.
        // Si ya existe otra variante del mismo tour, se reutiliza su snapshot y se
        // actualizan las cantidades PER_PERSON y el prorrateo de las líneas hermanas.
        if (existingTourItems.Count == 0)
        {
            missing.AddRange(await itineraryCloner.CloneForItemAsync(booking, entity.Item, ct));
            missing.AddRange(await serviceCloner.CloneForItemAsync(booking, entity.Item, ct));
            missing.AddRange(
                await recommendationCloner.CloneForItemAsync(booking, entity.Item, ct)
            );
        }
        else
        {
            await itineraryCloner.SyncPerPersonQuantitiesAsync(
                booking.Id,
                [.. existingTourItems.Select(x => x.Id)],
                totalTourPax,
                ct
            );
            await BookingTourPricingSync.SyncSiblingPricesAsync(
                booking,
                existingTourItems,
                totalTourPax,
                uow,
                pricing,
                currencies,
                currencyConversion,
                ct
            );
        }

        BookingPackageRules.Refresh(booking, [.. existing, entity.Item]);

        var warnings = new List<BookingWarning>();
        if (entity.Item.Quantity > booking.PaxCount)
            warnings.Add(
                new BookingWarning(
                    "PAX_EXCEEDED",
                    $"«{entity.Item.TourName}» lleva {entity.Item.Quantity} pax y la cabecera {booking.PaxCount}."
                )
            );

        return entity.Item.ToResponse(
            entity.OptionalLabels,
            priceBreakdown: await explainer.ExplainAsync(entity.Item, booking.MainCurrency, ct),
            missingTranslations: missing,
            warnings: warnings
        );
    }

    private sealed record BuiltLine(
        BookingItem Item,
        IReadOnlyList<BookingItemValue> OptionalValues,
        IReadOnlyList<string> OptionalLabels,
        IReadOnlyList<MissingTranslation> Missing
    );

    private async Task<BuiltLine> BuildVariantLineAsync(
        AddBookingItemCommand request,
        Booking booking,
        IReadOnlyList<BookingItem> existing,
        Guid tourId,
        int totalTourPax,
        CancellationToken ct
    )
    {
        var tour = await tours.FindByIdAsync(tourId, ct);
        if (tour is null || !tour.IsActive)
            throw new NotFoundException($"Tour con Id '{tourId}' no encontrado o archivado.");

        var combination = request.TourAttributeValueIds ?? [];

        // Se cotiza ANTES de materializar: el cálculo busca la variante por firma contra la base,
        // y la que provisionamos acá todavía no está guardada. Da lo mismo igual, porque una
        // variante recién creada no puede tener tramos configurados.
        var price = await pricing.CalculateAsync(
            tourId,
            combination,
            request.Quantity,
            totalTourPax,
            ct
        );
        var provisioned = await provisioner.GetOrCreateAsync(tourId, combination, ct);

        // Ejes Never: no entran en la combinación ni cambian el precio, pero operaciones los
        // necesita, así que se validan contra el tarifario y viajan como dato de la línea.
        var optional = await combinations.ResolveOptionalAsync(
            tourId,
            request.OptionalValueIds ?? [],
            ct
        );

        var linePrice = await ConvertAsync(booking, price.CurrencyId, price.PricePerPax, ct);

        var locale = await ResolveLocaleAsync(booking, ct);
        var frozenTour = await freezer.FreezeAsync(
            CatalogEntityTypes.Tour,
            [tourId],
            NameField,
            locale,
            ct
        );
        // Un tour sin nombre en ningún idioma es un dato roto del catálogo, pero la línea no puede
        // quedar sin texto: se deja constancia y se sigue.
        var tourName =
            frozenTour.Values.GetValueOrDefault(tourId) ?? $"Tour {tourId.ToString()[..8]}";

        // El nombre visible de cada valor vive en i18n, no en pricing. Sin resolverlo la etiqueta
        // se congela en códigos ("PRIVATE · ADULT"), que es lo que después lee el asesor en la
        // reserva y el manifiesto.
        var valueIds = provisioned
            .Values.Select(x => x.Value.VariantAttributeValueId)
            .Concat(optional.Select(x => x.Value.VariantAttributeValueId))
            .Distinct()
            .ToList();
        var frozenNames = await freezer.FreezeAsync(
            VariantAttributeValueEntityType,
            valueIds,
            NameField,
            locale,
            ct
        );
        var names = frozenNames.Values;

        // Venta sin variante: la etiqueta queda vacía y se congela como precio base.
        var variantLabel = provisioned.BuildLabel(id => names.GetValueOrDefault(id));
        if (string.IsNullOrWhiteSpace(variantLabel))
            variantLabel = "Precio base";

        var item = BookingItem.ForVariant(
            booking.Id,
            tourId,
            tourName,
            provisioned.Variant.Id,
            variantLabel,
            request.Quantity,
            linePrice,
            BookingPackageRules.NextTourSortOrder(existing)
        );

        var values = new List<BookingItemValue>(optional.Count);
        var labels = new List<string>(optional.Count);
        foreach (var (value, line) in optional)
        {
            var label =
                names.GetValueOrDefault(value.VariantAttributeValueId)
                ?? value.VariantAttributeValue.Code;
            values.Add(new BookingItemValue(item.Id, value.Id, line.VariantAttributeId, label));
            labels.Add(label);
        }

        return new BuiltLine(item, values, labels, [.. frozenTour.Missing, .. frozenNames.Missing]);
    }

    private async Task<string> ResolveLocaleAsync(Booking booking, CancellationToken ct)
    {
        var language = await languages.FindByIdAsync(booking.LanguageId, ct);
        return language?.Code ?? string.Empty;
    }

    /// <summary>
    /// Convierte al tipo de cambio de HOY, no al de la fecha de viaje: se cotiza al cambio del
    /// día, y una fecha futura rara vez tiene tasa cargada. Tasa y fecha se congelan en la línea.
    /// </summary>
    private async Task<LinePrice> ConvertAsync(
        Booking booking,
        Guid originalCurrencyId,
        decimal amount,
        CancellationToken ct
    )
    {
        var originalCurrency = await currencies.FindByIdAsync(originalCurrencyId, ct);
        if (originalCurrency is null)
            throw new NotFoundException(
                $"Moneda con Id '{originalCurrencyId}' no encontrada en el catálogo."
            );

        var mainCurrency = await currencies.GetByCodeAsync(booking.MainCurrency, ct);
        if (mainCurrency is null)
            throw new NotFoundException(
                $"Moneda '{booking.MainCurrency}' no encontrada en el catálogo."
            );

        var conversion = await currencyConversion.ConvertAsync(
            amount,
            originalCurrency.Id,
            mainCurrency.Id,
            DateOnly.FromDateTime(DateTime.UtcNow),
            originalCurrency.Code,
            booking.MainCurrency,
            ct
        );

        return new LinePrice(
            amount,
            originalCurrency.Code,
            conversion.ConvertedAmount,
            conversion.ExchangeRateUsed,
            conversion.RateDate
        );
    }
}
