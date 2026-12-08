using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using I18n.Domain.Entities;
using I18n.Domain.Repositories;
using I18n.Domain.Translatable;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Storage.Abstractions;
using Suppliers.Domain.Entities;
using Suppliers.Domain.Repositories;

namespace Catalog.Application.Tours;

/// <summary>
/// Copia un tour en uno nuevo, sección por sección, dentro de la transacción del handler que lo
/// invoca (<see cref="Commands.DuplicateTourCommandHandler"/>). No hace flush: cada repositorio
/// hace <c>Add</c> sobre el mismo <c>DbContext</c> scoped y el <c>CommandHandler</c> commitea todo
/// junto. Los textos se copian de i18n.entity_translations reemplazando sólo el <c>EntityId</c>;
/// los vínculos a catálogos compartidos (servicios, recomendaciones, etiquetas, monedas, ejes y
/// valores de variación, proveedores) se conservan tal cual.
/// </summary>
public sealed class TourDuplicator(
    ITourRepository tours,
    IEntityTranslationRepository translations,
    IItineraryRepository itineraries,
    IItineraryCostRepository itineraryCosts,
    ITourCategoryLinkRepository categoryLinks,
    ITourDestinationLinkRepository destinationLinks,
    ITourTagLinkRepository tagLinks,
    ITourServiceRepository services,
    ITourRecommendationRepository recommendations,
    ITourImageRepository images,
    IStorageService storage,
    ITourTariffRepository tariffs,
    ITourAttributeLineRepository lines,
    ITourAttributeValueRepository values,
    ITourVariantRepository variants,
    ITourVariantValueRepository variantValues,
    IVariantPriceTierRepository tiers
)
{
    private const string NameField = "name";
    private const string DescriptionField = "description";
    private const string DefaultCopyName = "Tour (copia)";

    public async Task<DuplicateTourResult> DuplicateAsync(
        Tour source,
        string? name,
        IReadOnlySet<string> sections,
        CancellationToken ct
    )
    {
        var tour = new Tour(source.Days, source.Nights);
        tours.Add(tour);

        var (resolvedName, resolvedDescription) = await CopyDetailsAsync(
            source.Id,
            tour.Id,
            name,
            ct
        );

        if (sections.Contains(DuplicateTourSections.Itinerary))
            await CopyItineraryAsync(source.Id, tour.Id, ct);
        if (sections.Contains(DuplicateTourSections.Classification))
            await CopyClassificationAsync(source.Id, tour.Id, ct);
        if (sections.Contains(DuplicateTourSections.Services))
            await CopyServicesAsync(source.Id, tour.Id, ct);
        if (sections.Contains(DuplicateTourSections.Recommendations))
            await CopyRecommendationsAsync(source.Id, tour.Id, ct);
        if (sections.Contains(DuplicateTourSections.Images))
            await CopyImagesAsync(source.Id, tour.Id, ct);
        if (sections.Contains(DuplicateTourSections.Pricing))
            await CopyPricingAsync(source.Id, tour.Id, ct);

        return new DuplicateTourResult(tour, resolvedName, resolvedDescription);
    }

    private async Task<(string Name, string? Description)> CopyDetailsAsync(
        Guid sourceId,
        Guid newId,
        string? name,
        CancellationToken ct
    )
    {
        var rows = await translations.FindForEntityAsync(CatalogEntityTypes.Tour, sourceId, ct: ct);
        var sourceName = rows.Where(row =>
                IsField(row, NameField) && IsLocale(row, TranslatableRegistry.AdminLocale)
            )
            .Select(row => row.Value)
            .FirstOrDefault();
        var sourceDescription = rows.Where(row =>
                IsField(row, DescriptionField) && IsLocale(row, TranslatableRegistry.AdminLocale)
            )
            .Select(row => row.Value)
            .FirstOrDefault();

        var finalName =
            !string.IsNullOrWhiteSpace(name) ? name.Trim()
            : string.IsNullOrWhiteSpace(sourceName) ? DefaultCopyName
            : $"{sourceName} (copia)";

        var esNameWritten = false;
        foreach (var row in rows)
        {
            var value = row.Value;
            if (IsField(row, NameField) && IsLocale(row, TranslatableRegistry.AdminLocale))
            {
                value = finalName;
                esNameWritten = true;
            }

            translations.Add(
                new EntityTranslation(CatalogEntityTypes.Tour, newId, row.Locale, row.Field, value)
            );
        }

        // El origen puede no tener nombre en español (dato cargado por fuera de la app): el
        // duplicado igual nace con uno.
        if (!esNameWritten)
            translations.Add(
                new EntityTranslation(
                    CatalogEntityTypes.Tour,
                    newId,
                    TranslatableRegistry.AdminLocale,
                    NameField,
                    finalName
                )
            );

        return (finalName, sourceDescription);
    }

    private async Task CopyItineraryAsync(Guid sourceId, Guid newId, CancellationToken ct)
    {
        var sourceDays = await itineraries.FindByTourAsync(sourceId, ct);
        if (sourceDays.Count == 0)
            return;

        var sourceDayIds = sourceDays.Select(day => day.Id).ToList();
        var texts = await translations.FindForEntitiesAsync(
            [CatalogEntityTypes.Itinerary],
            sourceDayIds,
            ct: ct
        );
        var costs = await itineraryCosts.ListByItineraryIdsAsync(sourceDayIds, ct);

        var dayMap = new Dictionary<Guid, Itinerary>();
        foreach (var sourceDay in sourceDays)
        {
            var day = new Itinerary(newId, sourceDay.DayNumber);
            itineraries.Add(day);
            dayMap[sourceDay.Id] = day;
        }

        foreach (var text in texts)
            if (dayMap.TryGetValue(text.EntityId, out var day))
                translations.Add(
                    new EntityTranslation(
                        CatalogEntityTypes.Itinerary,
                        day.Id,
                        text.Locale,
                        text.Field,
                        text.Value
                    )
                );

        foreach (var cost in costs)
            if (dayMap.TryGetValue(cost.ItineraryId, out var day))
                itineraryCosts.Add(
                    new ItineraryCost(
                        day.Id,
                        cost.ServiceId,
                        cost.SupplierId,
                        cost.BillingUnit,
                        cost.Quantity,
                        cost.UnitPrice,
                        cost.CurrencyId
                    )
                );
    }

    private async Task CopyClassificationAsync(Guid sourceId, Guid newId, CancellationToken ct)
    {
        foreach (var link in await categoryLinks.FindByTourAsync(sourceId, ct))
            categoryLinks.Add(new TourCategoryLink(newId, link.TourCategoryId));

        foreach (var link in await destinationLinks.FindByTourAsync(sourceId, ct))
            destinationLinks.Add(new TourDestinationLink(newId, link.DestinationId));

        foreach (var link in await tagLinks.FindByTourAsync(sourceId, ct))
            tagLinks.Add(new TourTagLink(newId, link.TagId));
    }

    private async Task CopyServicesAsync(Guid sourceId, Guid newId, CancellationToken ct)
    {
        foreach (var link in await services.FindByTourAsync(sourceId, ct))
            services.Add(
                new TourService(
                    newId,
                    link.ServiceId,
                    link.IsIncluded,
                    link.SortOrder,
                    link.IsOptional
                )
            );
    }

    private async Task CopyRecommendationsAsync(Guid sourceId, Guid newId, CancellationToken ct)
    {
        foreach (var link in await recommendations.FindByTourAsync(sourceId, ct))
            recommendations.Add(new TourRecommendation(newId, link.RecommendationId));
    }

    private async Task CopyImagesAsync(Guid sourceId, Guid newId, CancellationToken ct)
    {
        var sourceImages = (await images.FindByTourAsync(sourceId, ct))
            .Where(image => image.IsActive)
            .ToList();
        if (sourceImages.Count == 0)
            return;

        var sourceImageIds = sourceImages.Select(image => image.Id).ToList();
        var alts = await translations.FindForEntitiesAsync(
            [CatalogEntityTypes.TourImage],
            sourceImageIds,
            ct: ct
        );
        var altsByImage = alts.GroupBy(alt => alt.EntityId)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var sourceImage in sourceImages)
        {
            var downloaded = await storage.DownloadFileAsync(sourceImage.File.Url, ct);
            var stored = await storage.UploadForEntityAsync<TourImage>(
                newId,
                nameof(TourImage.File),
                new StorageFileDto(
                    downloaded.Data,
                    sourceImage.File.FileName,
                    sourceImage.File.FileName,
                    sourceImage.File.ContentType ?? downloaded.Metadata.ContentType,
                    downloaded.Metadata.Size
                ),
                ct
            );

            var image = new TourImage(newId, stored, sourceImage.SortOrder);
            if (sourceImage.IsCover)
                image.MarkAsCover();
            images.Add(image);

            if (altsByImage.TryGetValue(sourceImage.Id, out var imageAlts))
                foreach (var alt in imageAlts)
                    translations.Add(
                        new EntityTranslation(
                            CatalogEntityTypes.TourImage,
                            image.Id,
                            alt.Locale,
                            alt.Field,
                            alt.Value
                        )
                    );
        }
    }

    private async Task CopyPricingAsync(Guid sourceId, Guid newId, CancellationToken ct)
    {
        var sourceTariff = await tariffs.GetByTourIdAsync(sourceId, ct);
        if (sourceTariff is not null)
            tariffs.Add(
                new TourTariff(
                    newId,
                    sourceTariff.BasePrice,
                    sourceTariff.CurrencyId,
                    sourceTariff.BasePriceSource,
                    sourceTariff.CalculatedBasePrice
                )
            );

        var sourceLines = (await lines.ListByTourAsync(sourceId, ct))
            .Where(line => line.IsActive)
            .ToList();
        var sourceValues = (await values.ListByTourAsync(sourceId, ct))
            .Where(value => value.IsActive)
            .ToList();
        var valuesByLine = sourceValues
            .GroupBy(value => value.TourAttributeLineId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var valueMap = new Dictionary<Guid, TourAttributeValue>();
        foreach (var sourceLine in sourceLines)
        {
            var line = new TourAttributeLine(
                newId,
                sourceLine.VariantAttributeId,
                sourceLine.CreationMode,
                sourceLine.SortOrder
            );
            lines.Add(line);

            if (!valuesByLine.TryGetValue(sourceLine.Id, out var lineValues))
                continue;

            foreach (var sourceValue in lineValues)
            {
                var value = new TourAttributeValue(
                    line.Id,
                    sourceValue.VariantAttributeValueId,
                    sourceValue.PriceExtra
                );
                values.Add(value);
                valueMap[sourceValue.Id] = value;
            }
        }

        await CopyVariantsAsync(sourceId, newId, valueMap, ct);
    }

    private async Task CopyVariantsAsync(
        Guid sourceId,
        Guid newId,
        IReadOnlyDictionary<Guid, TourAttributeValue> valueMap,
        CancellationToken ct
    )
    {
        var sourceVariants = (await variants.ListByTourAsync(sourceId, ct))
            .Where(variant => variant.IsActive)
            .ToList();
        if (sourceVariants.Count == 0)
            return;

        var sourceVariantValues = await variantValues.ListByVariantsAsync(
            [.. sourceVariants.Select(variant => variant.Id)],
            ct
        );
        var valuesByVariant = sourceVariantValues
            .GroupBy(value => value.TourVariantId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var sourceTiers = await tiers.ListByVariantsAsync(
            [.. sourceVariants.Select(variant => variant.Id)],
            ct
        );
        var tiersByVariant = sourceTiers
            .GroupBy(tier => tier.TourVariantId)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var sourceVariant in sourceVariants)
        {
            if (!valuesByVariant.TryGetValue(sourceVariant.Id, out var combination))
                continue;

            // Si un valor de la combinación quedó fuera del mapa (por ejemplo archivado), la
            // variante se omite entera antes que crear algo a medias.
            var mapped = combination
                .Select(sourceValue =>
                    valueMap.TryGetValue(sourceValue.TourAttributeValueId, out var value)
                        ? value
                        : null
                )
                .ToList();
            if (mapped.Any(value => value is null))
                continue;

            var variant = new TourVariant(newId, [.. mapped.Select(value => value!.Id)]);
            variants.Add(variant);

            foreach (var sourceValue in combination)
                variantValues.Add(
                    new TourVariantValue(
                        variant.Id,
                        valueMap[sourceValue.TourAttributeValueId].Id,
                        sourceValue.VariantAttributeId
                    )
                );

            if (!tiersByVariant.TryGetValue(sourceVariant.Id, out var variantTiers))
                continue;

            foreach (var tier in variantTiers)
                tiers.Add(
                    new VariantPriceTier(variant.Id, tier.MinPax, tier.MaxPax, tier.PricePerPax)
                );
        }
    }

    private static bool IsField(EntityTranslation translation, string field) =>
        string.Equals(translation.Field, field, StringComparison.OrdinalIgnoreCase);

    private static bool IsLocale(EntityTranslation translation, string locale) =>
        string.Equals(translation.Locale, locale, StringComparison.OrdinalIgnoreCase);
}

public sealed record DuplicateTourResult(Tour Tour, string Name, string? Description);
