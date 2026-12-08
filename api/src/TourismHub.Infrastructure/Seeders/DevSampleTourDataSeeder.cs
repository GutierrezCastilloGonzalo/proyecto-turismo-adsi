using System.Security.Cryptography;
using System.Text;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using I18n.Application.Services;
using I18n.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pricing.Domain.Entities;
using Pricing.Domain.I18n;
using Setup.Application.Seeders;

namespace TourismHub.Infrastructure.Seeders;

/// <summary>
/// Catálogo de muestra para desarrollo: 4 variantes reales del Camino Inca a Machu Picchu
/// (tour + itinerario + tarifas), tomadas como referencia de una operadora real en Cusco para
/// tener datos verosímiles con los que probar la app (no corre en producción). Ejercita a
/// propósito los casos del modelo de variantes: extras negativos (estudiante y niño abaratan),
/// un tour con un solo eje (Camino Inca 2 días), y tramos por volumen (4-6 vs 7-12, y 2-2).
/// </summary>
public sealed class DevSampleTourDataSeeder(
    DbContext db,
    IEntityTranslationSync translationSync,
    IHostEnvironment env,
    ILogger<DevSampleTourDataSeeder> logger
) : IStartupSeeder
{
    public string Name => "Dev.SampleIncaTrailCatalog";
    public int Order => 90;

    public string ComputeHash() =>
        Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes("v2:wayki-trek-inca-trail-variants"))
        );

    public async Task SeedAsync(CancellationToken ct)
    {
        if (!env.IsDevelopment())
        {
            logger.LogDebug("Seeder {Name} omitido: no es ambiente Development.", Name);
            return;
        }

        var usd = await db.Set<Currency>().FirstOrDefaultAsync(c => c.Code == "USD", ct);
        if (usd is null)
        {
            logger.LogWarning(
                "Seeder {Name} omitido: no se encontró la moneda USD en el catálogo.",
                Name
            );
            return;
        }

        await SeedClassicGroupAsync(usd.Id, ct);
        await SeedShortGroupAsync(usd.Id, ct);
        await SeedFamiliesAsync(usd.Id, ct);
        await SeedCouplesAsync(usd.Id, ct);

        await db.SaveChangesAsync(ct);
        logger.LogInformation(
            "Seeder {Name} sembró 4 tours de muestra (Camino Inca) con itinerarios y tarifas.",
            Name
        );
    }

    private async Task<bool> TourExistsAsync(string name, CancellationToken ct)
    {
        return await db.Set<EntityTranslation>()
            .AnyAsync(
                t =>
                    t.EntityType == CatalogEntityTypes.Tour
                    && t.Field == "name"
                    && t.Locale == "es"
                    && t.Value == name,
                ct
            );
    }

    // Camino Inca Clásico 4D/3N — Grupo Compartido (4 a 6 pax).
    private async Task SeedClassicGroupAsync(Guid usdId, CancellationToken ct)
    {
        const string name = "Camino Inca Clásico 4D/3N — Grupo Compartido";
        if (await TourExistsAsync(name, ct))
        {
            logger.LogDebug("Tour '{Name}' ya existe, se omite para no alterar datos.", name);
            return;
        }

        var tour = new Tour(days: 4, nights: 3);
        db.Set<Tour>().Add(tour);
        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Tour,
            tour.Id,
            TranslationFieldValues.NameDescription(
                name,
                "Los 44 km clásicos del Camino Inca en grupos reducidos de 4 a 6 personas, cruzando el paso de Warmiwañusca (4,215 msnm) y llegando a Machu Picchu por la Puerta del Sol (Intipunku)."
            ),
            ct
        );

        await AddDayAsync(
            tour.Id,
            1,
            "Km 82 a Wayllabamba",
            "Recorrido de 12 km pasando por las ruinas de Llactapata, con vista al nevado Verónica. Campamento en Wayllabamba (3,000 msnm).",
            ct
        );
        await AddDayAsync(
            tour.Id,
            2,
            "Wayllabamba a Pacaymayo",
            "La etapa más exigente: 16 km ascendiendo hasta el paso de Warmiwañusca (4,215 msnm), el punto más alto de la ruta, para luego descender al campamento de Pacaymayo.",
            ct
        );
        await AddDayAsync(
            tour.Id,
            3,
            "Pacaymayo a Wiñay Wayna",
            "16 km por el bosque nuboso, visitando los sitios arqueológicos de Sayacmarca y Phuyupatamarca. Último campamento en Wiñay Wayna.",
            ct
        );
        await AddDayAsync(
            tour.Id,
            4,
            "Wiñay Wayna a Machu Picchu",
            "Ascenso final hasta Intipunku (Puerta del Sol) para ver el amanecer sobre Machu Picchu, seguido de una visita guiada a la ciudadela.",
            ct
        );

        // Base = adulto compartido. Estudiante abarata, que es el caso que justifica permitir
        // extras negativos. Además lleva tramos: 4-6 pax paga distinto que un grupo grande.
        var classicValues = await AddTariffAsync(
            tour.Id,
            1200.00m,
            usdId,
            [
                ("SERVICE_MODALITY", [("SHARED", 0m)]),
                ("PASSENGER_TYPE", [("ADULT", 0m), ("STUDENT", -89.00m)]),
            ],
            ct
        );

        AddVariantWithTiers(
            tour.Id,
            [classicValues["SERVICE_MODALITY:SHARED"], classicValues["PASSENGER_TYPE:ADULT"]],
            [(4, 6, 1200.00m), (7, 12, 1090.00m)]
        );
    }

    // Camino Inca Corto 2D/1N — Grupo Compartido. Sin tramo de grupo ni modalidad: solo varía
    // por tipo de pasajero, a propósito para ejercitar una tarifa con la mayoría de ejes en null.
    private async Task SeedShortGroupAsync(Guid usdId, CancellationToken ct)
    {
        const string name = "Camino Inca Corto 2D/1N — Grupo Compartido";
        if (await TourExistsAsync(name, ct))
        {
            logger.LogDebug("Tour '{Name}' ya existe, se omite para no alterar datos.", name);
            return;
        }

        var tour = new Tour(days: 2, nights: 1);
        db.Set<Tour>().Add(tour);
        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Tour,
            tour.Id,
            TranslationFieldValues.NameDescription(
                name,
                "Versión corta de 11 km, ideal para quienes tienen poco tiempo: tren hasta el Km 104, caminata de un día hasta Intipunku y noche en Aguas Calientes antes de la visita guiada a Machu Picchu."
            ),
            ct
        );

        await AddDayAsync(
            tour.Id,
            1,
            "Cusco – Km 104 – Machu Picchu",
            "Tren hasta el Km 104, caminata de 11 km pasando por Chachabamba y Wiñay Wayna hasta Intipunku, con la primera vista de Machu Picchu. Noche en Aguas Calientes.",
            ct
        );
        await AddDayAsync(
            tour.Id,
            2,
            "Aguas Calientes – Machu Picchu – Cusco",
            "Visita guiada a Machu Picchu al amanecer (2 a 3 horas) y retorno a Cusco en tren.",
            ct
        );

        // Un solo eje a propósito: este tour no distingue modalidad, así que su tarifario tiene
        // una sola línea y las combinaciones son de un valor.
        await AddTariffAsync(
            tour.Id,
            670.00m,
            usdId,
            [("PASSENGER_TYPE", [("ADULT", 0m), ("STUDENT", -50.00m), ("CHILD", -80.00m)])],
            ct
        );
    }

    // Camino Inca 4D/3N — Familias. Misma ruta que la clásica, modalidad privada.
    private async Task SeedFamiliesAsync(Guid usdId, CancellationToken ct)
    {
        const string name = "Camino Inca 4D/3N — Familias";
        if (await TourExistsAsync(name, ct))
        {
            logger.LogDebug("Tour '{Name}' ya existe, se omite para no alterar datos.", name);
            return;
        }

        var tour = new Tour(days: 4, nights: 3);
        db.Set<Tour>().Add(tour);
        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Tour,
            tour.Id,
            TranslationFieldValues.NameDescription(
                name,
                "La misma ruta clásica del Camino Inca, con ritmo y logística adaptados para viajar en familia, y guía especializado en grupos con niños."
            ),
            ct
        );

        await AddDayAsync(
            tour.Id,
            1,
            "Km 82 a Wayllabamba",
            "12 km a ritmo familiar, con paradas para descansar y explorar las ruinas de Llactapata.",
            ct
        );
        await AddDayAsync(
            tour.Id,
            2,
            "Wayllabamba a Pacaymayo",
            "Cruce del paso de Warmiwañusca (4,215 msnm) con acompañamiento cercano del guía para niños y adultos.",
            ct
        );
        await AddDayAsync(
            tour.Id,
            3,
            "Pacaymayo a Wiñay Wayna",
            "Recorrido por el bosque nuboso y los sitios arqueológicos de Sayacmarca y Phuyupatamarca.",
            ct
        );
        await AddDayAsync(
            tour.Id,
            4,
            "Wiñay Wayna a Machu Picchu",
            "Llegada a Intipunku y visita guiada a la ciudadela, con explicaciones adaptadas para los más jóvenes.",
            ct
        );

        await AddTariffAsync(
            tour.Id,
            1469.00m,
            usdId,
            [
                ("SERVICE_MODALITY", [("PRIVATE", 0m)]),
                ("PASSENGER_TYPE", [("ADULT", 0m), ("STUDENT", -89.00m), ("CHILD", -98.00m)]),
            ],
            ct
        );
    }

    // Camino Inca 4D/3N — Parejas Exploradoras. Modalidad privada con tramo de grupo fijo (2-2).
    private async Task SeedCouplesAsync(Guid usdId, CancellationToken ct)
    {
        const string name = "Camino Inca 4D/3N — Parejas Exploradoras";
        if (await TourExistsAsync(name, ct))
        {
            logger.LogDebug("Tour '{Name}' ya existe, se omite para no alterar datos.", name);
            return;
        }

        var tour = new Tour(days: 4, nights: 3);
        db.Set<Tour>().Add(tour);
        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Tour,
            tour.Id,
            TranslationFieldValues.NameDescription(
                name,
                "El Camino Inca clásico en modalidad privada para parejas, con guía especializado y servicios premium a lo largo de toda la ruta."
            ),
            ct
        );

        await AddDayAsync(
            tour.Id,
            1,
            "Km 82 a Wayllabamba",
            "12 km iniciales, ideales para ambientarse juntos al ritmo de la caminata.",
            ct
        );
        await AddDayAsync(
            tour.Id,
            2,
            "Wayllabamba a Pacaymayo",
            "Cruce del paso de Warmiwañusca (4,215 msnm), la etapa más desafiante de la ruta.",
            ct
        );
        await AddDayAsync(
            tour.Id,
            3,
            "Pacaymayo a Wiñay Wayna",
            "Bosque nuboso y sitios arqueológicos de Sayacmarca y Phuyupatamarca.",
            ct
        );
        await AddDayAsync(
            tour.Id,
            4,
            "Wiñay Wayna a Machu Picchu",
            "Amanecer en Intipunku y visita guiada a Machu Picchu.",
            ct
        );

        var couplesValues = await AddTariffAsync(
            tour.Id,
            2282.00m,
            usdId,
            [
                ("SERVICE_MODALITY", [("PRIVATE", 0m)]),
                ("PASSENGER_TYPE", [("ADULT", 0m), ("STUDENT", -89.00m)]),
            ],
            ct
        );

        // Servicio para dos: el tramo fija el precio exacto de la pareja.
        AddVariantWithTiers(
            tour.Id,
            [couplesValues["SERVICE_MODALITY:PRIVATE"], couplesValues["PASSENGER_TYPE:ADULT"]],
            [(2, 2, 2282.00m)]
        );
    }

    private async Task AddDayAsync(
        Guid tourId,
        int dayNumber,
        string title,
        string description,
        CancellationToken ct
    )
    {
        var itinerary = new Itinerary(tourId, dayNumber);
        db.Set<Itinerary>().Add(itinerary);
        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Itinerary,
            itinerary.Id,
            TranslationFieldValues.TitleDescription(title, description),
            ct
        );
    }

    /// <summary>
    /// Arma el tarifario del tour: precio base por pasajero más los ejes por los que varía, con el
    /// extra de cada valor. Los ejes y valores globales los siembra
    /// <c>Pricing.VariantAttributeCatalog</c> (Order 25), así que acá ya existen.
    /// Devuelve los valores creados indexados por "EJE:VALOR" para poder armar variantes con tramos.
    /// </summary>
    private async Task<Dictionary<string, TourAttributeValue>> AddTariffAsync(
        Guid tourId,
        decimal basePrice,
        Guid currencyId,
        (string Attribute, (string Value, decimal Extra)[] Values)[] axes,
        CancellationToken ct
    )
    {
        db.Set<TourTariff>().Add(new TourTariff(tourId, basePrice, currencyId));

        var created = new Dictionary<string, TourAttributeValue>(StringComparer.Ordinal);

        foreach (var (axisIndex, axis) in axes.Index())
        {
            var attribute = await db.Set<VariantAttribute>()
                .FirstOrDefaultAsync(x => x.Code == axis.Attribute, ct);
            if (attribute is null)
            {
                logger.LogWarning(
                    "Seeder {Name}: no se encontró el eje '{Axis}'; se omite.",
                    Name,
                    axis.Attribute
                );
                continue;
            }

            var line = new TourAttributeLine(tourId, attribute.Id, sortOrder: axisIndex);
            db.Set<TourAttributeLine>().Add(line);

            foreach (var (valueCode, extra) in axis.Values)
            {
                var catalogValue = await db.Set<VariantAttributeValue>()
                    .FirstOrDefaultAsync(
                        x => x.VariantAttributeId == attribute.Id && x.Code == valueCode,
                        ct
                    );
                if (catalogValue is null)
                {
                    logger.LogWarning(
                        "Seeder {Name}: no se encontró el valor '{Axis}:{Value}'; se omite.",
                        Name,
                        axis.Attribute,
                        valueCode
                    );
                    continue;
                }

                var tourValue = new TourAttributeValue(line.Id, catalogValue.Id, extra);
                db.Set<TourAttributeValue>().Add(tourValue);
                created[$"{axis.Attribute}:{valueCode}"] = tourValue;
            }
        }

        return created;
    }

    /// <summary>
    /// Materializa una combinación y le cuelga tramos por volumen, para tener en dev al menos un
    /// caso donde el precio sale del tramo y no de base + extras.
    /// </summary>
    private void AddVariantWithTiers(
        Guid tourId,
        IReadOnlyList<TourAttributeValue> combination,
        (int MinPax, int MaxPax, decimal PricePerPax)[] tiers
    )
    {
        if (combination.Count == 0)
            return;

        var variant = new TourVariant(tourId, [.. combination.Select(x => x.Id)]);
        db.Set<TourVariant>().Add(variant);

        foreach (var value in combination)
        {
            var line = db.Set<TourAttributeLine>()
                .Local.First(x => x.Id == value.TourAttributeLineId);
            db.Set<TourVariantValue>()
                .Add(new TourVariantValue(variant.Id, value.Id, line.VariantAttributeId));
        }

        foreach (var (minPax, maxPax, pricePerPax) in tiers)
            db.Set<VariantPriceTier>()
                .Add(new VariantPriceTier(variant.Id, minPax, maxPax, pricePerPax));
    }
}
