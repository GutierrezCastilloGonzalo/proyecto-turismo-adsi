using System.Security.Cryptography;
using System.Text;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using I18n.Application.Services;
using I18n.Domain.Entities;
using I18n.Domain.Translatable;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using People.Domain.Entities;
using People.Domain.Enums;
using Pricing.Domain.Entities;
using Sales.Domain.Entities;
using Setup.Application.Seeders;
using Storage.Abstractions;

namespace TourismHub.Infrastructure.Seeders;

/// <summary>
/// Enriquece el catálogo sembrado por <see cref="DevSampleTourDataSeeder"/>: itinerario más
/// detallado, imágenes reales (descargadas de Wayki Trek y subidas a R2) para 2 de los 4 tours,
/// servicios incluidos/no incluidos, recomendaciones, y reservas de ejemplo. Dev-only.
/// <para>
/// Va en un seeder separado (Order 91) en vez de ampliar el original: así el v1 ya aplicado no
/// cambia de forma, y cada sub-paso de acá valida su propia existencia antes de crear (el gate de
/// <c>__SeedHistory</c> sólo protege que <see cref="SeedAsync"/> completo no se repita — si se
/// interrumpe a la mitad, un reintento no debe duplicar lo que ya alcanzó a crear).
/// </para>
/// </summary>
public sealed class DevSampleBookingCatalogSeeder(
    DbContext db,
    IEntityTranslationSync translationSync,
    IStorageService storage,
    IHttpClientFactory httpClientFactory,
    IHostEnvironment env,
    ILogger<DevSampleBookingCatalogSeeder> logger
) : IStartupSeeder
{
    public string Name => "Dev.SampleBookingCatalogEnrichment";
    public int Order => 91;

    public string ComputeHash() =>
        Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes("v1:wayki-trek-enrichment-and-bookings"))
        );

    private const string ClassicGroupName = "Camino Inca Clásico 4D/3N — Grupo Compartido";
    private const string ShortGroupName = "Camino Inca Corto 2D/1N — Grupo Compartido";
    private const string FamiliesName = "Camino Inca 4D/3N — Familias";
    private const string CouplesName = "Camino Inca 4D/3N — Parejas Exploradoras";

    public async Task SeedAsync(CancellationToken ct)
    {
        if (!env.IsDevelopment())
        {
            logger.LogDebug("Seeder {Name} omitido: no es ambiente Development.", Name);
            return;
        }

        var tourIds = await db.Set<EntityTranslation>()
            .Where(t =>
                t.EntityType == CatalogEntityTypes.Tour
                && t.Field == "name"
                && t.Locale == "es"
                && (
                    t.Value == ClassicGroupName
                    || t.Value == ShortGroupName
                    || t.Value == FamiliesName
                    || t.Value == CouplesName
                )
            )
            .ToDictionaryAsync(t => t.Value, t => t.EntityId, ct);

        if (
            !tourIds.TryGetValue(ClassicGroupName, out var classicId)
            || !tourIds.TryGetValue(ShortGroupName, out var shortId)
            || !tourIds.TryGetValue(FamiliesName, out var familiesId)
            || !tourIds.TryGetValue(CouplesName, out var couplesId)
        )
        {
            logger.LogWarning(
                "Seeder {Name} omitido: no se encontraron los 4 tours de {Base} — ¿corrió ya?",
                Name,
                nameof(DevSampleTourDataSeeder)
            );
            return;
        }

        await EnrichItinerariesAsync(classicId, shortId, familiesId, couplesId, ct);
        await SeedServicesAndRecommendationsAsync(classicId, shortId, familiesId, couplesId, ct);
        await SeedImagesAsync(classicId, familiesId, ct);
        await SeedBookingsAsync(classicId, familiesId, shortId, ct);

        logger.LogInformation(
            "Seeder {Name} enriqueció el catálogo de muestra (itinerario, servicios, recomendaciones, imágenes, reservas).",
            Name
        );
    }

    // ---------------------------------------------------------------- Itinerario más detallado

    private async Task EnrichItinerariesAsync(
        Guid classicId,
        Guid shortId,
        Guid familiesId,
        Guid couplesId,
        CancellationToken ct
    )
    {
        await UpsertItineraryDaysAsync(classicId, ClassicItinerary, ct);
        await UpsertItineraryDaysAsync(shortId, ShortItinerary, ct);
        await UpsertItineraryDaysAsync(familiesId, FamiliesItinerary, ct);
        await UpsertItineraryDaysAsync(couplesId, CouplesItinerary, ct);
    }

    private async Task UpsertItineraryDaysAsync(
        Guid tourId,
        (int Day, string Title, string Description)[] days,
        CancellationToken ct
    )
    {
        var existing = await db.Set<Itinerary>()
            .Where(i => i.TourId == tourId)
            .ToDictionaryAsync(i => i.DayNumber, ct);

        foreach (var day in days)
        {
            // Solo insertamos si el día no existe; si ya existe, no sobreescribimos ("chancamos")
            // el título o descripción que el usuario o compañero ya haya configurado.
            if (!existing.TryGetValue(day.Day, out var itinerary))
            {
                itinerary = new Itinerary(tourId, day.Day);
                db.Set<Itinerary>().Add(itinerary);
                await db.SaveChangesAsync(ct);

                await translationSync.UpsertAdminLocaleAsync(
                    CatalogEntityTypes.Itinerary,
                    itinerary.Id,
                    TranslationFieldValues.TitleDescription(day.Title, day.Description),
                    ct
                );
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private static readonly (int Day, string Title, string Description)[] ClassicItinerary =
    [
        (
            1,
            "Km 82 a Wayllabamba",
            "La ruta arranca en el Km 82 de la vía férrea, tras el control de acceso. Son 12 km de caminata moderada bordeando el río Urubamba y pasando por el sitio arqueológico de Llactapata, con el nevado Verónica (5,682 msnm) de fondo. Almuerzo en el camino y cena caliente en el campamento de Wayllabamba (3,000 msnm), el poblado más grande de toda la ruta."
        ),
        (
            2,
            "Wayllabamba a Pacaymayo",
            "La etapa más exigente de las cuatro: 16 km con un ascenso sostenido de casi 1,200 metros hasta Warmiwañusca ('Mujer Muerta', 4,215 msnm), el punto más alto de todo el Camino Inca. Tras el paso, un descenso pronunciado lleva al campamento de Pacaymayo (3,600 msnm), donde se sirven las tres comidas del día."
        ),
        (
            3,
            "Pacaymayo a Wiñay Wayna",
            "La jornada más larga en distancia (16 km) pero de desnivel más suave, cruzando un segundo paso a 3,950 msnm y descendiendo hacia el bosque nuboso. En el camino se visitan los complejos arqueológicos de Runkurakay, Sayacmarca y Phuyupatamarca, este último con terrazas circulares y vista al valle del Urubamba. Último campamento en Wiñay Wayna (2,650 msnm), a pasos del sitio arqueológico homónimo."
        ),
        (
            4,
            "Wiñay Wayna a Machu Picchu",
            "Salida antes del amanecer (entre 3:30 y 4:00 a.m.) para llegar a la Puerta del Sol (Intipunku) con las primeras luces, tras un tramo final conocido como 'la escalera del gringo'. Desde Intipunku la vista de Machu Picchu es la recompensa a los 44 km recorridos. Visita guiada de 2 horas a la ciudadela y bajada a Aguas Calientes para el retorno en tren."
        ),
    ];

    private static readonly (int Day, string Title, string Description)[] ShortItinerary =
    [
        (
            1,
            "Cusco – Km 104 – Machu Picchu",
            "Traslado en tren desde Ollantaytambo hasta el Km 104 (2,150 msnm), punto de inicio exclusivo de esta variante corta. Caminata de 11 km y 6 a 7 horas, pasando por el sitio arqueológico de Chachabamba (2,050 msnm) y ascendiendo hasta Wiñay Wayna (2,650 msnm), el punto más alto del día. El tramo final llega a Intipunku para la primera vista de Machu Picchu antes de bajar a Aguas Calientes, donde se pernocta en un hotel 3 estrellas."
        ),
        (
            2,
            "Aguas Calientes – Machu Picchu – Cusco",
            "Bus de subida a Machu Picchu antes del amanecer para una visita guiada de 2 a 3 horas por la ciudadela con luz de la mañana, cuando hay menos afluencia de visitantes. Tiempo libre para explorar por cuenta propia y retorno en tren expedición a Ollantaytambo, con traslado final a Cusco."
        ),
    ];

    private static readonly (int Day, string Title, string Description)[] FamiliesItinerary =
    [
        (
            1,
            "Km 82 a Wayllabamba",
            "12 km a ritmo pausado, con paradas frecuentes para descansar y explorar las ruinas de Llactapata. El guía ajusta el paso según la edad de los niños del grupo. Campamento en Wayllabamba (3,000 msnm) con cena temprana."
        ),
        (
            2,
            "Wayllabamba a Pacaymayo",
            "El cruce de Warmiwañusca (4,215 msnm) se hace con acompañamiento cercano del guía y paradas de aclimatación cada 30 a 40 minutos. Con este ritmo controlado, los niños suelen completar la etapa en un tiempo similar al de los adultos. Campamento en Pacaymayo (3,600 msnm)."
        ),
        (
            3,
            "Pacaymayo a Wiñay Wayna",
            "Recorrido de 16 km por el bosque nuboso con paradas educativas en Sayacmarca y Phuyupatamarca, donde el guía explica la función de las terrazas incas de forma adaptada para los más jóvenes. Última noche de campamento en Wiñay Wayna."
        ),
        (
            4,
            "Wiñay Wayna a Machu Picchu",
            "Ascenso final a Intipunku con salida algo más tarde que la variante estándar, pensada para que los niños descansen mejor. Visita guiada a Machu Picchu con explicaciones adaptadas y tiempo extra para fotos en los miradores principales, antes del descenso a Aguas Calientes."
        ),
    ];

    private static readonly (int Day, string Title, string Description)[] CouplesItinerary =
    [
        (
            1,
            "Km 82 a Wayllabamba",
            "12 km iniciales en modalidad privada, sin mezclarse con otros grupos, a un ritmo que la pareja define junto al guía. Campamento en Wayllabamba (3,000 msnm) con carpas independientes."
        ),
        (
            2,
            "Wayllabamba a Pacaymayo",
            "Cruce de Warmiwañusca (4,215 msnm), la etapa más exigente de la ruta, con paradas fotográficas en los miradores del paso. Campamento privado en Pacaymayo (3,600 msnm)."
        ),
        (
            3,
            "Pacaymayo a Wiñay Wayna",
            "16 km por el bosque nuboso visitando Sayacmarca y Phuyupatamarca, con más tiempo en cada sitio arqueológico al no depender del ritmo de un grupo grande. Última noche de campamento en Wiñay Wayna."
        ),
        (
            4,
            "Wiñay Wayna a Machu Picchu",
            "Amanecer en Intipunku y visita guiada privada a Machu Picchu, con tiempo flexible para fotos antes de bajar a Aguas Calientes para el almuerzo de despedida y el retorno en tren."
        ),
    ];

    // -------------------------------------------------------- Servicios (incluye/no incluye)

    private static readonly (string Name, bool IsIncluded)[] ClassicServices =
    [
        ("Porteador personal (8 kg)", true),
        ("Bastones de trekking (par)", true),
        ("Visita a la comunidad de porteadores", true),
        ("Alimentación completa durante la ruta", true),
        ("Transporte terrestre y traslados", true),
        ("Permisos oficiales de ingreso al Camino Inca", true),
        ("Guía profesional", true),
        ("Equipo de camping premium", true),
        ("Entrada a Machu Picchu", true),
        ("Entrada Huayna Picchu / Montaña Machu Picchu", false),
        ("Propinas para porteadores, cocinero y guía", false),
        ("Seguro de viaje", false),
        ("Primer desayuno (antes de iniciar la caminata el día 1)", false),
    ];

    private static readonly (string Name, bool IsIncluded)[] ShortServices =
    [
        ("Tren turístico (ida y vuelta)", true),
        ("Transporte terrestre y traslados", true),
        ("Guía profesional", true),
        ("Hospedaje 3 estrellas en Aguas Calientes", true),
        ("Entrada a Machu Picchu", true),
        ("Bastones de trekking (par)", false),
        ("Entrada Huayna Picchu / Montaña Machu Picchu", false),
        ("Propinas para el guía", false),
        ("Comidas no indicadas en el itinerario", false),
        ("Seguro de viaje", false),
    ];

    private static readonly (string Name, bool IsIncluded)[] FamiliesServices =
    [
        ("Porteador personal (8 kg)", true),
        ("Saco de dormir", true),
        ("Bastones de trekking (par)", true),
        ("Visita a la comunidad de porteadores", true),
        ("Alimentación completa durante la ruta", true),
        ("Guía profesional", true),
        ("Transporte terrestre y traslados", true),
        ("Permisos oficiales de ingreso al Camino Inca", true),
        ("Equipo de camping premium", true),
        ("Almuerzo de despedida en Aguas Calientes", true),
        ("Entrada a Machu Picchu", true),
        ("Entrada Huayna Picchu / Montaña Machu Picchu", false),
        ("Propinas para porteadores, cocinero y guía", false),
        ("Seguro de viaje", false),
    ];

    private static readonly (string Name, bool IsIncluded)[] CouplesServices =
    [
        ("Porteador personal (8 kg)", true),
        ("Saco de dormir", true),
        ("Bastones de trekking (par)", true),
        ("Visita a la comunidad de porteadores", true),
        ("Alimentación completa durante la ruta", true),
        ("Guía profesional", true),
        ("Transporte terrestre y traslados", true),
        ("Permisos oficiales de ingreso al Camino Inca", true),
        ("Equipo de camping premium", true),
        ("Almuerzo de despedida en Aguas Calientes", true),
        ("Entrada a Machu Picchu", true),
        ("Entrada Huayna Picchu / Montaña Machu Picchu", false),
        ("Propinas para porteadores, cocinero y guía", false),
        ("Seguro de viaje", false),
    ];

    private static readonly string[] SharedRecommendations =
    [
        "Llevar bloqueador solar y lentes de sol",
        "Llevar efectivo en soles para gastos personales",
        "Aclimatarse al menos un día en Cusco antes de iniciar",
        "Llevar ropa por capas: el clima varía mucho entre el día y la noche",
        "Usar botas de trekking ya probadas previamente",
        "Llevar repelente de insectos",
        "Llevar copia física del pasaporte: es obligatoria en el control de ingreso",
        "Llevar una linterna frontal para los campamentos",
    ];

    private async Task SeedServicesAndRecommendationsAsync(
        Guid classicId,
        Guid shortId,
        Guid familiesId,
        Guid couplesId,
        CancellationToken ct
    )
    {
        // Cache en memoria: Service/Recommendation son catálogos globales reutilizados por varios
        // tours en esta misma corrida, y EF no ve entidades recién agregadas-pero-no-guardadas
        // desde una query nueva — sin este cache, el mismo nombre se crearía duplicado por tour.
        var serviceCache = await LoadTranslatedNameCacheAsync(CatalogEntityTypes.Service, ct);
        var recommendationCache = await LoadTranslatedNameCacheAsync(
            CatalogEntityTypes.Recommendation,
            ct
        );

        await LinkServicesAsync(classicId, ClassicServices, serviceCache, ct);
        await LinkServicesAsync(shortId, ShortServices, serviceCache, ct);
        await LinkServicesAsync(familiesId, FamiliesServices, serviceCache, ct);
        await LinkServicesAsync(couplesId, CouplesServices, serviceCache, ct);

        foreach (var tourId in new[] { classicId, shortId, familiesId, couplesId })
            await LinkRecommendationsAsync(tourId, SharedRecommendations, recommendationCache, ct);

        await db.SaveChangesAsync(ct);
    }

    private async Task<Dictionary<string, Guid>> LoadTranslatedNameCacheAsync(
        string entityType,
        CancellationToken ct
    ) =>
        await db.Set<EntityTranslation>()
            .Where(t => t.EntityType == entityType && t.Field == "name" && t.Locale == "es")
            .ToDictionaryAsync(t => t.Value, t => t.EntityId, ct);

    private async Task LinkServicesAsync(
        Guid tourId,
        (string Name, bool IsIncluded)[] items,
        Dictionary<string, Guid> cache,
        CancellationToken ct
    )
    {
        foreach (var (name, isIncluded) in items)
        {
            var serviceId = await EnsureServiceAsync(name, cache, ct);
            var linked = await db.Set<TourService>()
                .AnyAsync(x => x.TourId == tourId && x.ServiceId == serviceId, ct);
            if (!linked)
                db.Set<TourService>().Add(new TourService(tourId, serviceId, isIncluded));
        }
    }

    private async Task<Guid> EnsureServiceAsync(
        string name,
        Dictionary<string, Guid> cache,
        CancellationToken ct
    )
    {
        if (cache.TryGetValue(name, out var id))
            return id;

        var existingId = await db.Set<EntityTranslation>()
            .Where(t =>
                t.EntityType == CatalogEntityTypes.Service
                && t.Field == "name"
                && t.Locale == "es"
                && t.Value == name
            )
            .Select(t => (Guid?)t.EntityId)
            .FirstOrDefaultAsync(ct);

        if (existingId.HasValue)
        {
            cache[name] = existingId.Value;
            return existingId.Value;
        }

        var service = Service.Create();
        db.Set<Service>().Add(service);
        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Service,
            service.Id,
            TranslationFieldValues.NameOnly(name),
            ct
        );
        cache[name] = service.Id;
        return service.Id;
    }

    private async Task LinkRecommendationsAsync(
        Guid tourId,
        string[] names,
        Dictionary<string, Guid> cache,
        CancellationToken ct
    )
    {
        foreach (var name in names)
        {
            var recommendationId = await EnsureRecommendationAsync(name, cache, ct);
            var linked = await db.Set<TourRecommendation>()
                .AnyAsync(x => x.TourId == tourId && x.RecommendationId == recommendationId, ct);
            if (!linked)
                db.Set<TourRecommendation>().Add(new TourRecommendation(tourId, recommendationId));
        }
    }

    private async Task<Guid> EnsureRecommendationAsync(
        string name,
        Dictionary<string, Guid> cache,
        CancellationToken ct
    )
    {
        if (cache.TryGetValue(name, out var id))
            return id;

        var existingId = await db.Set<EntityTranslation>()
            .Where(t =>
                t.EntityType == CatalogEntityTypes.Recommendation
                && t.Field == "name"
                && t.Locale == "es"
                && t.Value == name
            )
            .Select(t => (Guid?)t.EntityId)
            .FirstOrDefaultAsync(ct);

        if (existingId.HasValue)
        {
            cache[name] = existingId.Value;
            return existingId.Value;
        }

        var recommendation = Recommendation.Create();
        db.Set<Recommendation>().Add(recommendation);
        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Recommendation,
            recommendation.Id,
            TranslationFieldValues.NameOnly(name),
            ct
        );
        cache[name] = recommendation.Id;
        return recommendation.Id;
    }

    // ------------------------------------------------------------------------------ Imágenes

    private async Task SeedImagesAsync(Guid classicId, Guid familiesId, CancellationToken ct)
    {
        await SeedTourImagesAsync(
            classicId,
            [
                (
                    "https://images.example.com/demo-tour.webp",
                    "machu-picchu-panoramica.webp",
                    "Vista panorámica de Machu Picchu desde el mirador superior"
                ),
                (
                    "https://images.example.com/demo-tour.webp",
                    "grupo-camino-inca.webp",
                    "Grupo de trekking en una etapa del Camino Inca"
                ),
            ],
            ct
        );

        await SeedTourImagesAsync(
            familiesId,
            [
                (
                    "https://images.example.com/demo-tour.webp",
                    "camino-inca-familias.webp",
                    "Familia recorriendo el Camino Inca junto a su guía"
                ),
                (
                    "https://images.example.com/demo-tour.webp",
                    "grupo-camino-inca-2.webp",
                    "Grupo de trekking cruzando un tramo del Camino Inca"
                ),
            ],
            ct
        );
    }

    private async Task SeedTourImagesAsync(
        Guid tourId,
        (string SourceUrl, string FileName, string AltText)[] images,
        CancellationToken ct
    )
    {
        var existingCount = await db.Set<TourImage>().CountAsync(x => x.TourId == tourId, ct);
        if (existingCount > 0)
            return; // Ya se subieron en una corrida anterior — no reintentar (evitaría duplicar en R2).

        var http = httpClientFactory.CreateClient();
        var index = 0;

        foreach (var (sourceUrl, fileName, altText) in images)
        {
            byte[] bytes;
            try
            {
                bytes = await http.GetByteArrayAsync(sourceUrl, ct);
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Seeder {Name}: no se pudo descargar {Url}, se omite esta imagen.",
                    Name,
                    sourceUrl
                );
                continue;
            }

            Storage.Domain.ValueObjects.StoredFile stored;
            try
            {
                var dto = new StorageFileDto(
                    Buffer: bytes,
                    Filename: fileName,
                    OriginalName: fileName,
                    ContentType: "image/webp"
                );

                stored = await storage.UploadForEntityAsync<TourImage>(
                    tourId,
                    x => x.File,
                    dto,
                    ct
                );
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Seeder {Name}: storage no disponible para {Url}, se usa referencia directa.",
                    Name,
                    sourceUrl
                );
                stored = new Storage.Domain.ValueObjects.StoredFile(
                    sourceUrl,
                    fileName,
                    "image/webp"
                );
            }

            var image = new TourImage(tourId, stored, index);
            if (index == 0)
                image.MarkAsCover();
            index++;

            db.Set<TourImage>().Add(image);
            await translationSync.UpsertAdminLocaleAsync(
                CatalogEntityTypes.TourImage,
                image.Id,
                TranslationFieldValues.AltText(altText),
                ct
            );
        }

        await db.SaveChangesAsync(ct);
    }

    // -------------------------------------------------------------------------- Reservas

    private sealed record BookingLineSeed(
        string? ServiceModality,
        string? PassengerType,
        int Quantity
    );

    /// <summary>
    /// Resuelve la combinación pedida contra el tarifario del tour y devuelve la variante (creándola
    /// si hace falta, igual que una venta real), su etiqueta congelada y el precio por pasajero.
    /// Replica a mano lo que en runtime hacen VariantPricingService + TourVariantProvisioner: acá no
    /// se pueden usar, porque el seeder trabaja contra el DbContext y no por repositorios.
    /// </summary>
    private async Task<(
        TourVariant Variant,
        string Label,
        decimal PricePerPax
    )?> ResolveVariantLineAsync(Guid tourId, BookingLineSeed line, CancellationToken ct)
    {
        var tariff = await db.Set<TourTariff>().FirstOrDefaultAsync(x => x.TourId == tourId, ct);
        if (tariff is null)
        {
            logger.LogWarning(
                "Seeder {Name}: el tour {TourId} no tiene tarifario, se omite la línea.",
                Name,
                tourId
            );
            return null;
        }

        var wanted = new[] { line.ServiceModality, line.PassengerType }
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToHashSet(StringComparer.Ordinal);

        var tourValues = await db.Set<TourAttributeValue>()
            .Include(x => x.TourAttributeLine)
            .Include(x => x.VariantAttributeValue)
            .Where(x => x.TourAttributeLine.TourId == tourId)
            .ToListAsync(ct);

        var chosen = tourValues
            .Where(x => wanted.Contains(x.VariantAttributeValue.Code))
            .OrderBy(x => x.TourAttributeLine.SortOrder)
            .ToList();

        var expectedAxes = tourValues.Select(x => x.TourAttributeLineId).Distinct().Count();
        if (chosen.Count != expectedAxes)
        {
            logger.LogWarning(
                "Seeder {Name}: la combinación {Modality}/{PaxType} no cubre los {Axes} ejes del tour {TourId}, se omite la línea.",
                Name,
                line.ServiceModality,
                line.PassengerType,
                expectedAxes,
                tourId
            );
            return null;
        }

        var signature = TourVariant.BuildSignature([.. chosen.Select(x => x.Id)]);
        var variant =
            db.Set<TourVariant>().Local.FirstOrDefault(x => x.CombinationSignature == signature)
            ?? await db.Set<TourVariant>()
                .FirstOrDefaultAsync(
                    x => x.TourId == tourId && x.CombinationSignature == signature,
                    ct
                );

        if (variant is null)
        {
            variant = new TourVariant(tourId, [.. chosen.Select(x => x.Id)]);
            db.Set<TourVariant>().Add(variant);
            foreach (var value in chosen)
                db.Set<TourVariantValue>()
                    .Add(
                        new TourVariantValue(
                            variant.Id,
                            value.Id,
                            value.TourAttributeLine.VariantAttributeId
                        )
                    );
        }

        var tier = await db.Set<VariantPriceTier>()
            .FirstOrDefaultAsync(
                x =>
                    x.TourVariantId == variant.Id
                    && x.MinPax <= line.Quantity
                    && x.MaxPax >= line.Quantity,
                ct
            );

        var pricePerPax = tier?.PricePerPax ?? tariff.BasePrice + chosen.Sum(x => x.PriceExtra);
        var label = string.Join(" · ", chosen.Select(x => x.VariantAttributeValue.Code));

        return (variant, label, pricePerPax);
    }

    private async Task SeedBookingsAsync(
        Guid classicId,
        Guid familiesId,
        Guid shortId,
        CancellationToken ct
    )
    {
        var language = await db.Set<Language>().FirstOrDefaultAsync(l => l.Code == "en", ct);
        var usd = await db.Set<Currency>().FirstOrDefaultAsync(c => c.Code == "USD", ct);
        if (language is null || usd is null)
        {
            logger.LogWarning(
                "Seeder {Name}: falta el idioma 'en' o la moneda 'USD', se omiten las reservas de muestra.",
                Name
            );
            return;
        }

        var customer1 = await EnsureCustomerAsync(
            "Laura",
            "Bennett",
            IdDocumentType.Passport,
            "US048213765",
            language.Id,
            ct
        );
        var customer2 = await EnsureCustomerAsync(
            "Thomas",
            "Whitfield",
            IdDocumentType.Passport,
            "GB774213980",
            language.Id,
            ct
        );
        var seller = await EnsureSellerAsync("Ana", "Quispe", IdDocumentType.Dni, "70123456", ct);

        await EnsureBookingAsync(
            "BK-2026-SEED1",
            classicId,
            customer1,
            seller,
            language.Id,
            new DateOnly(2026, 11, 5),
            confirm: true,
            cancel: false,
            [new BookingLineSeed("SHARED", "ADULT", 2)],
            ct
        );

        await EnsureBookingAsync(
            "BK-2026-SEED2",
            familiesId,
            customer2,
            seller,
            language.Id,
            new DateOnly(2027, 1, 15),
            confirm: false,
            cancel: false,
            [
                new BookingLineSeed("PRIVATE", "ADULT", 2),
                new BookingLineSeed("PRIVATE", "CHILD", 1),
            ],
            ct
        );

        await EnsureBookingAsync(
            "BK-2026-SEED3",
            shortId,
            customer1,
            seller,
            language.Id,
            new DateOnly(2026, 10, 1),
            confirm: false,
            cancel: true,
            [new BookingLineSeed(null, "ADULT", 1)],
            ct
        );
    }

    /// <summary>
    /// Resuelve (o crea) la NaturalPerson por documento, mismo patrón que <c>PersonResolver</c>
    /// usa en los command handlers reales — reescrito acá porque esa clase es <c>internal</c> a
    /// Sales.Application.
    /// </summary>
    private async Task<NaturalPerson> EnsurePersonAsync(
        string firstName,
        string lastName,
        IdDocumentType documentType,
        string documentNumber,
        CancellationToken ct
    )
    {
        var normalized = NaturalPerson.NormalizeDocument(documentNumber);
        var person = await db.Set<NaturalPerson>()
            .FirstOrDefaultAsync(
                p => p.DocumentType == documentType && p.NormalizedDocumentNumber == normalized,
                ct
            );

        if (person is not null)
            return person;

        person = new NaturalPerson(firstName, documentType, documentNumber, lastName);
        db.Set<NaturalPerson>().Add(person);
        await db.SaveChangesAsync(ct);
        return person;
    }

    private async Task<Guid> EnsureCustomerAsync(
        string firstName,
        string lastName,
        IdDocumentType documentType,
        string documentNumber,
        Guid languageId,
        CancellationToken ct
    )
    {
        var person = await EnsurePersonAsync(firstName, lastName, documentType, documentNumber, ct);

        var customer = await db.Set<Customer>()
            .FirstOrDefaultAsync(c => c.PersonId == person.Id, ct);
        if (customer is not null)
            return customer.Id;

        customer = new Customer(person.Id, languageId);
        db.Set<Customer>().Add(customer);
        await db.SaveChangesAsync(ct);
        return customer.Id;
    }

    private async Task<Guid> EnsureSellerAsync(
        string firstName,
        string lastName,
        IdDocumentType documentType,
        string documentNumber,
        CancellationToken ct
    )
    {
        var person = await EnsurePersonAsync(firstName, lastName, documentType, documentNumber, ct);

        var seller = await db.Set<Seller>().FirstOrDefaultAsync(s => s.PersonId == person.Id, ct);
        if (seller is not null)
            return seller.Id;

        seller = new Seller(person.Id);
        db.Set<Seller>().Add(seller);
        await db.SaveChangesAsync(ct);
        return seller.Id;
    }

    private async Task EnsureBookingAsync(
        string code,
        Guid tourId,
        Guid customerId,
        Guid sellerId,
        Guid languageId,
        DateOnly travelDate,
        bool confirm,
        bool cancel,
        IReadOnlyList<BookingLineSeed> lines,
        CancellationToken ct
    )
    {
        if (await db.Set<Booking>().AnyAsync(b => b.Code == code, ct))
            return;

        var booking = new Booking(
            code,
            customerId,
            sellerId,
            languageId,
            "USD",
            lines.Count == 0 ? 1 : lines.Max(x => x.Quantity),
            travelDate: travelDate
        );
        db.Set<Booking>().Add(booking);

        // Las reservas de muestra son de un solo tour: nombre del tour = nombre del paquete.
        var tourName =
            await db.Set<EntityTranslation>()
                .Where(t =>
                    t.EntityType == CatalogEntityTypes.Tour
                    && t.EntityId == tourId
                    && t.Field == "name"
                    && t.Locale == TranslatableRegistry.AdminLocale
                )
                .Select(t => t.Value)
                .FirstOrDefaultAsync(ct)
            ?? "Tour de muestra";
        booking.SetGeneratedName(tourName);

        decimal total = 0;
        var hasTourLine = false;
        foreach (var line in lines)
        {
            var resolved = await ResolveVariantLineAsync(tourId, line, ct);
            if (resolved is null)
                continue;

            var (variant, label, pricePerPax) = resolved.Value;
            var variantItem = BookingItem.ForVariant(
                booking.Id,
                tourId,
                tourName,
                variant.Id,
                label,
                line.Quantity,
                LinePrice.Same(pricePerPax, "USD"),
                sortOrder: 0
            );
            db.Set<BookingItem>().Add(variantItem);
            total += variantItem.Subtotal;
            hasTourLine = true;
        }

        booking.RecalculateTotal(total);
        if (confirm)
            booking.Confirm(hasTourLine);
        if (cancel)
            booking.Cancel();

        await db.SaveChangesAsync(ct);
    }
}
