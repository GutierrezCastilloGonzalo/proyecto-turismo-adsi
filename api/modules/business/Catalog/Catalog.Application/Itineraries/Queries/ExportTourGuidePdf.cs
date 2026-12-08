using Catalog.Application.Itineraries.Dtos;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using Documents.Abstractions;
using I18n.Application.EntityTranslations;
using I18n.Domain.Translatable;
using MediatR;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Itineraries.Queries;

public sealed record ExportTourGuidePdfQuery(Guid TourId, string? PreferredLocale)
    : IRequest<RenderedDocument>;

public sealed class ExportTourGuidePdfQueryHandler(
    ITourRepository tours,
    IItineraryRepository itineraries,
    ITourImageRepository images,
    ITourServiceRepository tourServices,
    ITourRecommendationRepository tourRecommendations,
    IHttpClientFactory httpClientFactory,
    IDocumentExporter exporter,
    ISender sender
) : IRequestHandler<ExportTourGuidePdfQuery, RenderedDocument>
{
    public async Task<RenderedDocument> Handle(
        ExportTourGuidePdfQuery request,
        CancellationToken ct
    )
    {
        // 1. Resolver locales: el solicitado y el de fallback
        var requested =
            TranslatableRegistry.CanonicalLocale(request.PreferredLocale)
            ?? TranslatableRegistry.AdminLocale;
        var fallback = string.Equals(
            requested,
            TranslatableRegistry.AdminLocale,
            StringComparison.OrdinalIgnoreCase
        )
            ? "en"
            : TranslatableRegistry.AdminLocale;

        // 2. Obtener el tour y sus días
        var tour =
            await tours.FindByIdAsync(request.TourId, ct)
            ?? throw new NotFoundException($"Tour con Id '{request.TourId}' no encontrado.");

        var days = await itineraries.FindByTourAsync(request.TourId, ct);
        var activeDays = days.Where(d => d.IsActive).OrderBy(d => d.DayNumber).ToList();

        var tourImages = await images.FindByTourAsync(request.TourId, ct);
        var activeImages = tourImages
            .Where(i => i.IsActive && !string.IsNullOrWhiteSpace(i.File.Url))
            .OrderByDescending(i => i.IsCover)
            .ThenBy(i => i.SortOrder)
            .Take(6)
            .ToList();

        // 3. Obtener servicios (incluidos y no incluidos) y recomendaciones del tour
        var tourServicesList = await tourServices.FindByTourAsync(request.TourId, ct);
        var includedServices = tourServicesList
            .Where(s => s.IsIncluded)
            .OrderBy(s => s.SortOrder)
            .ToList();
        var notIncludedServices = tourServicesList
            .Where(s => !s.IsIncluded)
            .OrderBy(s => s.SortOrder)
            .ToList();
        var recommendationsList = await tourRecommendations.FindByTourAsync(request.TourId, ct);

        // 4. Obtener traducciones en batch para Tour, Itinerarios, Imágenes, Servicios y Recomendaciones (sin N+1)
        var entityIds = new List<Guid> { tour.Id };
        entityIds.AddRange(activeDays.Select(d => d.Id));
        entityIds.AddRange(activeImages.Select(i => i.Id));
        entityIds.AddRange(includedServices.Select(s => s.ServiceId));
        entityIds.AddRange(notIncludedServices.Select(s => s.ServiceId));
        entityIds.AddRange(recommendationsList.Select(r => r.RecommendationId));

        var translations = await sender.Send(
            new GetEntityTranslationsByEntityIdsQuery
            {
                EntityTypes =
                [
                    CatalogEntityTypes.Tour,
                    CatalogEntityTypes.Itinerary,
                    CatalogEntityTypes.TourImage,
                    CatalogEntityTypes.Service,
                    CatalogEntityTypes.Recommendation,
                ],
                EntityIds = entityIds,
                Locales = [requested, fallback],
                Fields = ["name", "title", "description", "altText"],
            },
            ct
        );

        // Agrupar traducciones en diccionario (EntityId, Field, Locale)
        var dict = new Dictionary<(Guid EntityId, string Field, string Locale), string>();
        foreach (var t in translations)
        {
            if (!string.IsNullOrWhiteSpace(t.Value))
            {
                dict[(t.EntityId, t.Field.ToLowerInvariant(), t.Locale.ToLowerInvariant())] =
                    t.Value;
            }
        }

        // Función de resolución con fallback: requested -> fallback -> default
        string Resolve(Guid id, string field, string defaultVal = "")
        {
            var f = field.ToLowerInvariant();
            if (
                dict.TryGetValue((id, f, requested), out var primary)
                && !string.IsNullOrWhiteSpace(primary)
            )
                return primary;
            if (dict.TryGetValue((id, f, fallback), out var sec) && !string.IsNullOrWhiteSpace(sec))
                return sec;
            return defaultVal;
        }

        // 4. Descargar imágenes en paralelo con timeout controlado
        using var httpClient = httpClientFactory.CreateClient();
        httpClient.Timeout = TimeSpan.FromSeconds(5);
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
            "TourismHub/1.0 (contact@tourism-hub.dev)"
        );

        var imageTasks = activeImages.Select(async img =>
        {
            byte[]? bytes = null;
            try
            {
                bytes = await httpClient.GetByteArrayAsync(img.File.Url, ct);
            }
            catch
            {
                // Fallback silencioso si no hay conexión o falla la URL
            }

            var alt = Resolve(img.Id, "altText", "");
            var itinIds = img.Itineraries?.Select(x => x.ItineraryId).ToList() ?? [];
            if (itinIds.Count == 0 && img.ItineraryId.HasValue)
                itinIds.Add(img.ItineraryId.Value);

            return new TourGuideImageModel(
                AltText: string.IsNullOrWhiteSpace(alt) ? null : alt,
                Url: img.File.Url,
                ImageBytes: bytes,
                ItineraryId: itinIds.FirstOrDefault() == Guid.Empty
                    ? null
                    : itinIds.FirstOrDefault(),
                ItineraryIds: itinIds
            );
        });

        var loadedImages = await Task.WhenAll(imageTasks);

        var imagesByDay = new Dictionary<Guid, List<TourGuideImageModel>>();
        foreach (var img in loadedImages)
        {
            var dayIds =
                img.ItineraryIds?.ToList()
                ?? (img.ItineraryId.HasValue ? [img.ItineraryId.Value] : []);
            foreach (var dayId in dayIds)
            {
                if (!imagesByDay.TryGetValue(dayId, out var list))
                {
                    list = [];
                    imagesByDay[dayId] = list;
                }
                list.Add(img);
            }
        }

        // 5. Mapear al modelo estructurado de guía turística
        var tourTitle = Resolve(tour.Id, "name", $"Tour {tour.Days}D / {tour.Nights}N");
        var tourOverview = Resolve(tour.Id, "description");

        var resolvedIncludedServices = includedServices
            .Select(s => Resolve(s.ServiceId, "name"))
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .ToList();

        var resolvedNotIncludedServices = notIncludedServices
            .Select(s => Resolve(s.ServiceId, "name"))
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .ToList();

        var resolvedRecommendations = recommendationsList
            .Select(r => Resolve(r.RecommendationId, "name"))
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .ToList();

        var dayModels = activeDays
            .Select(d => new TourGuideDayModel(
                DayNumber: d.DayNumber,
                Title: Resolve(d.Id, "title", $"Día {d.DayNumber}"),
                Description: Resolve(d.Id, "description"),
                Images: imagesByDay.GetValueOrDefault(d.Id)
            ))
            .ToList();

        var documentModel = new TourGuideDocumentModel(
            TourId: tour.Id,
            TourTitle: tourTitle,
            TourOverview: string.IsNullOrWhiteSpace(tourOverview) ? null : tourOverview,
            TotalDays: tour.Days,
            TotalNights: tour.Nights,
            EffectiveLocale: requested,
            Days: dayModels,
            Images: loadedImages,
            IncludedServices: resolvedIncludedServices,
            NotIncludedServices: resolvedNotIncludedServices,
            Recommendations: resolvedRecommendations
        );

        // 6. Renderizar el PDF a través del motor Documents
        return await exporter.ExportAsync("tour-guide", ExportFormat.Pdf, documentModel, ct);
    }
}
