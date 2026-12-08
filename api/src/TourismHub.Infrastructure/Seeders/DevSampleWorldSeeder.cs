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
using Pricing.Domain.I18n;
using Setup.Application.Seeders;
using Suppliers.Domain.Entities;

namespace TourismHub.Infrastructure.Seeders;

/// <summary>
/// Mundo de muestra para desarrollo: 6 tours nuevos (Salkantay, Valle Sagrado,
/// City Tour, Humantay, 7 Colores, Machu Picchu en tren) con itinerarios, tarifas,
/// variantes y adicionales; ~12 proveedores cusqueños con servicios y costos por
/// itinerario; y 60 días de tipo de cambio USD/PEN.
/// Dev-only, idempotente por claves naturales (no duplica si se reintenta).
/// </summary>
public sealed class DevSampleWorldSeeder(
    DbContext db,
    IEntityTranslationSync translationSync,
    IHostEnvironment env,
    ILogger<DevSampleWorldSeeder> logger
) : IStartupSeeder
{
    public string Name => "Dev.SampleWorldSeed";
    public int Order => 92;

    public string ComputeHash() =>
        Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes("v6:world-seed-full-bilingual-tours-addons"))
        );

    public async Task SeedAsync(CancellationToken ct)
    {
        if (!env.IsDevelopment())
        {
            logger.LogDebug("Seeder {Name} omitido: no es ambiente Development.", Name);
            return;
        }

        var usd = await db.Set<Currency>().FirstOrDefaultAsync(c => c.Code == "USD", ct);
        var pen = await db.Set<Currency>().FirstOrDefaultAsync(c => c.Code == "PEN", ct);
        var eur = await db.Set<Currency>().FirstOrDefaultAsync(c => c.Code == "EUR", ct);
        if (usd is null || pen is null)
        {
            logger.LogWarning("Seeder {Name} omitido: faltan monedas USD/PEN.", Name);
            return;
        }

        await SeedExchangeRatesAsync(usd.Id, pen.Id, eur?.Id, ct);
        var services = await SeedServicesAsync(ct);
        await SeedRecommendationsAsync(ct);
        var suppliers = await SeedSuppliersAsync(usd.Id, pen.Id, services, ct);
        var tours = await SeedToursAsync(usd.Id, pen.Id, ct);
        await SeedItineraryCostsAsync(tours, services, suppliers, pen.Id, usd.Id, ct);
        await SeedTourServicesAsync(tours, services, ct);
        await SeedTourImagesAsync(tours, ct);

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seeder {Name} completado.", Name);
    }

    // ------------------------------------------------------------------ helpers

    private async Task<Guid?> FindTranslatedIdAsync(
        string entityType,
        string name,
        CancellationToken ct
    )
    {
        var row = await db.Set<EntityTranslation>()
            .FirstOrDefaultAsync(
                t =>
                    t.EntityType == entityType
                    && t.Field == "name"
                    && t.Locale == "es"
                    && t.Value == name,
                ct
            );
        return row?.EntityId;
    }

    private async Task UpsertTranslationAsync(
        string entityType,
        Guid entityId,
        string locale,
        string field,
        string value,
        CancellationToken ct
    )
    {
        var row = await db.Set<EntityTranslation>()
            .FirstOrDefaultAsync(
                t =>
                    t.EntityType == entityType
                    && t.EntityId == entityId
                    && t.Locale == locale
                    && t.Field == field,
                ct
            );

        if (row is null)
        {
            db.Set<EntityTranslation>()
                .Add(new EntityTranslation(entityType, entityId, locale, field, value));
        }
        else
        {
            row.UpdateValue(value);
        }

        await db.SaveChangesAsync(ct);
    }

    private async Task<Dictionary<string, Guid>> LoadNameCacheAsync(
        string entityType,
        CancellationToken ct
    ) =>
        await db.Set<EntityTranslation>()
            .Where(t => t.EntityType == entityType && t.Field == "name" && t.Locale == "es")
            .ToDictionaryAsync(t => t.Value, t => t.EntityId, ct);

    // ------------------------------------------------------------------ tipo de cambio

    private async Task SeedExchangeRatesAsync(
        Guid usdId,
        Guid penId,
        Guid? eurId,
        CancellationToken ct
    )
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var created = 0;
        for (var back = 0; back < 60; back++)
        {
            var date = today.AddDays(-back);
            var buy = Math.Round(3.72m + 0.06m * (decimal)Math.Sin(back / 5.0), 3);
            if (
                !await db.Set<ExchangeRate>()
                    .AnyAsync(
                        e =>
                            e.RateDate == date
                            && e.BaseCurrencyId == usdId
                            && e.TargetCurrencyId == penId,
                        ct
                    )
            )
            {
                db.Set<ExchangeRate>().Add(new ExchangeRate(date, usdId, penId, buy, buy + 0.025m));
                created++;
            }
        }

        if (eurId.HasValue)
        {
            for (var m = 0; m < 12; m++)
            {
                var date = new DateOnly(today.Year, today.Month, 1).AddMonths(-m);
                var buy = Math.Round(0.90m + 0.015m * (decimal)Math.Sin(m / 2.0), 4);
                if (
                    !await db.Set<ExchangeRate>()
                        .AnyAsync(
                            e =>
                                e.RateDate == date
                                && e.BaseCurrencyId == usdId
                                && e.TargetCurrencyId == eurId.Value,
                            ct
                        )
                )
                {
                    db.Set<ExchangeRate>()
                        .Add(new ExchangeRate(date, usdId, eurId.Value, buy, buy + 0.008m));
                    created++;
                }
            }
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seeder {Name}: {Count} filas de tipo de cambio.", Name, created);
    }

    // ------------------------------------------------------------------ servicios y recomendaciones

    private readonly record struct ServiceSeed(string Name, string Type, string? NameEn = null);

    private async Task<Dictionary<string, Guid>> SeedServicesAsync(CancellationToken ct)
    {
        var wanted = new ServiceSeed[]
        {
            new("Guía oficial de turismo (día)", "GUIDE", "Official tourist guide (day)"),
            new("Traslado turístico privado", "TRANSPORT", "Private tourist transfer"),
            new(
                "Bus turístico Cusco–Hidroeléctrica",
                "TRANSPORT",
                "Tourist bus Cusco–Hidroeléctrica"
            ),
            new("Tren Expedition ida y vuelta", "TICKET", "Round-trip Expedition train ticket"),
            new(
                "Entrada a Machu Picchu (circuito 2)",
                "TICKET",
                "Machu Picchu entrance ticket (circuit 2)"
            ),
            new(
                "Entrada a Machu Picchu con descuento (Menores / Niños)",
                "TICKET",
                "Machu Picchu entrance ticket (Child / Minor discount)"
            ),
            new("Boleto turístico del Cusco (BTC)", "TICKET", "Cusco Tourist Ticket (BTC)"),
            new(
                "Boleto turístico del Cusco para estudiantes/niños (BTC)",
                "TICKET",
                "Cusco Tourist Ticket for children/students (BTC)"
            ),
            new("Almuerzo turístico en el Valle", "MEAL", "Buffet lunch in Sacred Valley"),
            new("Desayuno andino", "MEAL", "Andean breakfast"),
            new("Menú infantil andino adaptado (niños)", "MEAL", "Adapted Andean children's meal"),
            new(
                "Cena buffet con show folclórico",
                "MEAL",
                "Buffet dinner with folklore dance show"
            ),
            new("Noche de hotel 3* en Cusco", "LODGING", "3-star hotel night in Cusco"),
            new("Noche de hotel en Aguas Calientes", "LODGING", "Hotel night in Aguas Calientes"),
            new(
                "Equipo de trekking (bastones + sleeping)",
                "OTHER",
                "Trekking gear (poles + sleeping bag)"
            ),
            new(
                "Carpa individual / Suplemento habitación simple (Single Traveler)",
                "LODGING",
                "Single tent / Single room supplement (Solo Traveler)"
            ),
            new(
                "Alquiler de caballo de auxilio y arriero (emergencia familiar)",
                "OTHER",
                "Emergency pack horse and wrangler rental"
            ),
        };

        var cache = await LoadNameCacheAsync(CatalogEntityTypes.Service, ct);
        foreach (var (name, type, nameEn) in wanted)
        {
            Guid serviceId;
            if (cache.TryGetValue(name, out var cachedId))
            {
                serviceId = cachedId;
            }
            else
            {
                var service = Service.Create();
                service.SetServiceType(type);
                db.Set<Service>().Add(service);
                await db.SaveChangesAsync(ct);
                await translationSync.UpsertAdminLocaleAsync(
                    CatalogEntityTypes.Service,
                    service.Id,
                    TranslationFieldValues.NameDescription(name, name),
                    ct
                );
                serviceId = service.Id;
                cache[name] = serviceId;
            }

            if (!string.IsNullOrWhiteSpace(nameEn))
            {
                await UpsertTranslationAsync(
                    CatalogEntityTypes.Service,
                    serviceId,
                    "en",
                    "name",
                    nameEn,
                    ct
                );
            }
        }

        return cache;
    }

    private async Task SeedRecommendationsAsync(CancellationToken ct)
    {
        var wanted = new (string Name, string NameEn)[]
        {
            ("Llevar protector solar y gorra", "Bring sunscreen and sun hat"),
            (
                "Aclimatarse 2 días en Cusco antes del tour",
                "Acclimatize 2 days in Cusco before mountain treks"
            ),
            (
                "Pasaporte vigente para ingresar a Machu Picchu",
                "Valid original passport required to enter Machu Picchu"
            ),
            ("Calzado de trekking con buena cocada", "Sturdy hiking boots with ankle grip"),
            (
                "Poncho de lluvia entre noviembre y marzo",
                "Rain poncho or waterproof jacket (Nov to Mar)"
            ),
            (
                "Llevar soles en efectivo para compras locales",
                "Carry cash in Peruvian Soles (PEN) for local purchases"
            ),
        };

        var cache = await LoadNameCacheAsync(CatalogEntityTypes.Recommendation, ct);
        foreach (var (name, nameEn) in wanted)
        {
            Guid recId;
            if (cache.TryGetValue(name, out var cachedId))
            {
                recId = cachedId;
            }
            else
            {
                var rec = Recommendation.Create();
                db.Set<Recommendation>().Add(rec);
                await db.SaveChangesAsync(ct);
                await translationSync.UpsertAdminLocaleAsync(
                    CatalogEntityTypes.Recommendation,
                    rec.Id,
                    TranslationFieldValues.NameOnly(name),
                    ct
                );
                recId = rec.Id;
                cache[name] = recId;
            }

            if (!string.IsNullOrWhiteSpace(nameEn))
            {
                await UpsertTranslationAsync(
                    CatalogEntityTypes.Recommendation,
                    recId,
                    "en",
                    "name",
                    nameEn,
                    ct
                );
            }
        }
    }

    // ------------------------------------------------------------------ proveedores

    private readonly record struct SupplierSeed(
        string Display,
        bool IsLegal,
        string DocNumber,
        string Category,
        (string Service, decimal NetCost, string Currency)[] Links,
        string? Phone = null,
        string? Email = null
    );

    private async Task<Dictionary<string, Guid>> SeedSuppliersAsync(
        Guid usdId,
        Guid penId,
        Dictionary<string, Guid> services,
        CancellationToken ct
    )
    {
        var currencies = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase)
        {
            ["USD"] = usdId,
            ["PEN"] = penId,
        };

        var wanted = new SupplierSeed[]
        {
            new(
                "Casa Andina Plaza Cusco",
                true,
                "20100100101",
                "Hoteles",
                [("Noche de hotel 3* en Cusco", 95m, "USD")],
                "+5184263000",
                "reservas@hotel-ejemplo.com"
            ),
            new(
                "Valle Lodge Urubamba",
                true,
                "20100100102",
                "Hoteles",
                [("Noche de hotel 3* en Cusco", 80m, "USD")],
                "+5184201000",
                "booking@vallelodge.pe"
            ),
            new(
                "Hatun Samay Aguas Calientes",
                true,
                "20100100103",
                "Hoteles",
                [("Noche de hotel en Aguas Calientes", 70m, "USD")],
                null,
                "info@hatunsamay.pe"
            ),
            new(
                "Tren Andino SAC",
                true,
                "20100100104",
                "Trenes",
                [("Tren Expedition ida y vuelta", 118m, "USD")],
                "+5184234567",
                "ventas@tren-ejemplo.com"
            ),
            new(
                "Cusco Vans EIRL",
                true,
                "20100100105",
                "Transportes",
                [
                    ("Traslado turístico privado", 60m, "USD"),
                    ("Bus turístico Cusco–Hidroeléctrica", 25m, "USD"),
                ]
            ),
            new(
                "Andean Roads SAC",
                true,
                "20100100106",
                "Transportes",
                [
                    ("Traslado turístico privado", 55m, "USD"),
                    ("Alquiler de caballo de auxilio y arriero (emergencia familiar)", 60m, "USD"),
                    (
                        "Carpa individual / Suplemento habitación simple (Single Traveler)",
                        35m,
                        "USD"
                    ),
                ],
                "+51987654321",
                null
            ),
            new(
                "Juan Mamani",
                false,
                "40123456",
                "Guías",
                [("Guía oficial de turismo (día)", 180m, "PEN")],
                "+51911222333",
                "juan.mamani@example.com"
            ),
            new(
                "María Huamán",
                false,
                "40234567",
                "Guías",
                [("Guía oficial de turismo (día)", 180m, "PEN")],
                "+51922333444",
                null
            ),
            new(
                "Alex Rivera",
                false,
                "US1234567",
                "Guías",
                [("Guía oficial de turismo (día)", 220m, "PEN")],
                "+51933444555",
                "alex.rivera.trek@gmail.com"
            ),
            new(
                "Pachapapa Restaurante",
                true,
                "20100100107",
                "Restaurantes",
                [
                    ("Almuerzo turístico en el Valle", 45m, "PEN"),
                    ("Cena buffet con show folclórico", 65m, "PEN"),
                    ("Menú infantil andino adaptado (niños)", 25m, "PEN"),
                ]
            ),
            new(
                "Café Ayllu",
                true,
                "20100100108",
                "Restaurantes",
                [("Desayuno andino", 18m, "PEN")],
                null,
                "hola@cafeayllu.pe"
            ),
            new(
                "Boletos Inka SAC",
                true,
                "20100100109",
                "Trenes",
                [
                    ("Entrada a Machu Picchu (circuito 2)", 152m, "PEN"),
                    ("Entrada a Machu Picchu con descuento (Menores / Niños)", 70m, "PEN"),
                    ("Boleto turístico del Cusco (BTC)", 130m, "PEN"),
                    ("Boleto turístico del Cusco para estudiantes/niños (BTC)", 70m, "PEN"),
                ]
            ),
        };

        var result = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in wanted)
        {
            Person? existing;
            if (s.IsLegal)
                existing = await db.Set<LegalEntity>()
                    .FirstOrDefaultAsync(x => x.Ruc == s.DocNumber, ct);
            else
                existing = await db.Set<NaturalPerson>()
                    .FirstOrDefaultAsync(
                        x => x.FirstName == s.Display && x.DocumentNumber == s.DocNumber,
                        ct
                    );

            Person person;
            if (existing is null)
            {
                person = s.IsLegal
                    ? new LegalEntity(s.Display, s.DocNumber)
                    : new NaturalPerson(
                        s.Display,
                        s.DocNumber.All(char.IsDigit)
                            ? IdDocumentType.Dni
                            : IdDocumentType.Passport,
                        s.DocNumber
                    );
                db.Set<Person>().Add(person);
                await db.SaveChangesAsync(ct);
                if (s.Phone is not null)
                    person.AddPhone(s.Phone, PhoneType.Mobile, true);
                if (s.Email is not null)
                    person.AddEmail(s.Email, ContactEmailType.Work, true);
                await db.SaveChangesAsync(ct);
            }
            else
            {
                person = existing;
                if (s.Phone is not null && !person.Phones.Any(p => p.Number == s.Phone))
                    person.AddPhone(s.Phone, PhoneType.Mobile, true);
                if (s.Email is not null && !person.ContactEmails.Any(e => e.Email == s.Email))
                    person.AddEmail(s.Email, ContactEmailType.Work, true);
            }

            var category = await db.Set<SupplierCategory>()
                .FirstOrDefaultAsync(c => c.Name == s.Category, ct);
            if (category is null)
            {
                logger.LogWarning("Seeder {Name}: sin categoría '{Cat}'.", Name, s.Category);
                continue;
            }

            var supplier = await db.Set<Supplier>()
                .FirstOrDefaultAsync(x => x.PersonId == person.Id, ct);
            if (supplier is null)
            {
                supplier = new Supplier(person.Id, category.Id);
                db.Set<Supplier>().Add(supplier);
                await db.SaveChangesAsync(ct);
            }

            foreach (var (serviceName, netCost, currency) in s.Links)
            {
                if (!services.TryGetValue(serviceName, out var serviceId))
                    continue;
                var exists = await db.Set<SupplierService>()
                    .AnyAsync(x => x.SupplierId == supplier.Id && x.ServiceId == serviceId, ct);
                if (!exists)
                    db.Set<SupplierService>()
                        .Add(
                            new SupplierService(
                                supplier.Id,
                                serviceId,
                                netCost,
                                currencies[currency]
                            )
                        );
            }

            await db.SaveChangesAsync(ct);
            result[s.Display] = supplier.Id;
        }

        return result;
    }

    // ------------------------------------------------------------------ tours

    private readonly record struct TourDay(
        string Title,
        string Description,
        string? TitleEn = null,
        string? DescriptionEn = null
    );

    private readonly record struct TourSeed(
        string Name,
        string Description,
        int Days,
        int Nights,
        decimal BasePrice,
        TourDay[] Itinerary,
        (string Attribute, (string Value, decimal Extra)[] Values)[] Axes,
        (string[] Combo, (int Min, int Max, decimal Price)[]? Tiers)[] Variants,
        string? NameEn = null,
        string? DescriptionEn = null
    );

    private async Task<Dictionary<string, Guid>> SeedToursAsync(
        Guid usdId,
        Guid penId,
        CancellationToken ct
    )
    {
        var tours = new TourSeed[]
        {
            new(
                "Salkantay 5D/4N — Trek Alternativo",
                "La ruta alterna por excelencia a Machu Picchu cruzando el imponente nevado Salkantay (6,271 msnm). Combina glaciares andinos, lagunas turquesas, baños termales y ceja de selva subtropical hasta llegar a la Maravilla del Mundo.",
                5,
                4,
                620m,
                [
                    new(
                        "Cusco – Mollepata – Challacancha – Soraypampa (Laguna Humantay)",
                        "• 04:30 AM: Recojo en el hotel de Cusco en transporte privado turístico.\n• 07:00 AM: Desayuno energético en Mollepata con productos andinos y vista panorámica del valle de Apurímac.\n• 09:30 AM: Inicio del trekking en Challacancha recorriendo el antiguo canal inca de regadío.\n• 01:00 PM: Llegada a Soraypampa (3,900 msnm) y almuerzo buffet andino en el campamento base.\n• 02:30 PM: Caminata de aclimatación de 1.5 horas hacia la impresionante Laguna Humantay (4,200 msnm) al pie del glaciar.\n• 05:00 PM: Descenso al campamento de Soraypampa, tiempo libre para fotos y descanso.\n• 07:00 PM: Cena caliente nutritiva y pernocte en domos panorámicos con vista a la Vía Láctea.",
                        "Cusco – Mollepata – Challacancha – Soraypampa (Humantay Lake)",
                        "• 04:30 AM: Hotel pickup in Cusco in private tourist transport.\n• 07:00 AM: Energy breakfast in Mollepata featuring Andean produce and panoramic views of the Apurímac valley.\n• 09:30 AM: Start of the trek at Challacancha following the ancient Inca irrigation canal.\n• 01:00 PM: Arrival at Soraypampa (3,900 masl) and Andean buffet lunch at base camp.\n• 02:30 PM: 1.5-hour acclimatization hike up to stunning Humantay Lake (4,200 masl) beneath the towering glacier.\n• 05:00 PM: Descent back to Soraypampa base camp, free time for photography and relaxation.\n• 07:00 PM: Hot nutritious dinner and overnight stay in sky domes under the Andean starry sky."
                    ),
                    new(
                        "Soraypampa – Soyrococha – Salkantaypampa (Campamento de Glaciar)",
                        "• 06:00 AM: Despertar con mate de coca caliente en las carpas domo.\n• 07:00 AM: Desayuno reconstituyente con avena andina, panqueques de quinua y café caliente.\n• 08:00 AM: Ascenso gradual por el valle glacial de Salkantaypampa observando la flora andina (ichu y queñuales).\n• 11:30 AM: Parada de descanso en Soyrococha (4,400 msnm) para hidratación y degustación de frutos secos.\n• 01:00 PM: Almuerzo caliente en campamento intermedio preparado en cocina de altura.\n• 02:30 PM: Caminata de exploración geológica hacia las morrenas frontales del nevado Salkantay (6,271 msnm).\n• 04:30 PM: Taller de aclimatación y ritual ancestral de 'Pikchu' (pago a la tierra) con hojas de coca sagradas.\n• 06:30 PM: Cena gourmet de montaña y charla informativa sobre el cruce del paso de altura al día siguiente.",
                        "Soraypampa – Soyrococha – Salkantaypampa (Glacier Camp)",
                        "• 06:00 AM: Morning wake-up call with hot coca tea served in your geodesic dome.\n• 07:00 AM: Strengthening breakfast with Andean oats, quinoa pancakes, and freshly brewed coffee.\n• 08:00 AM: Gentle climb through the glacial valley of Salkantaypampa admiring high Andean flora (ichu grass and polylepis trees).\n• 11:30 AM: Rest stop at Soyrococha (4,400 masl) for hydration and energy trail snacks.\n• 01:00 PM: Hot mountain lunch prepared by our specialized high-altitude expedition chef.\n• 02:30 PM: Geological exploration hike towards the terminal moraines of Mount Salkantay (6,271 masl).\n• 04:30 PM: Acclimatization workshop and traditional 'Pikchu' ceremony (offering to Mother Earth) with sacred coca leaves.\n• 06:30 PM: Warm mountain dinner and comprehensive briefing for crossing the summit pass tomorrow."
                    ),
                    new(
                        "Salkantaypampa – Abra Salkantay (4,630 m) – Huayracmachay – Chaullay",
                        "• 05:00 AM: Desayuno al alba y preparación de mochilas de ataque para el día más desafiante.\n• 06:00 AM: Ascenso en zigzag de 3 horas por la ladera rocosa hacia el punto más alto del circuito.\n• 08:45 AM: Conquista del Abra Salkantay (4,630 msnm), cumbre con majestuosas vistas de 360° a la Cordillera de Vilcabamba.\n• 09:30 AM: Sesión fotográfica y ofrenda tradicional con apachetas (torres ceremoniales de piedra).\n• 10:15 AM: Descenso pronunciado de 2 horas sobre terreno rocoso y morrenas hacia Huayracmachay.\n• 01:00 PM: Almuerzo reparador en Huayracmachay tras cruzar la frontera climática de la puna andina.\n• 02:30 PM: Entrada a la ceja de selva subtropical: cambio drástico de ecosistema con cascadas, orquídeas y helechos gigantes.\n• 05:30 PM: Llegada a la comunidad de Chaullay (2,900 msnm), acomodación en campamento con duchas.\n• 07:00 PM: Cena festiva celebrando el cruce exitoso del paso Salkantay y descanso reparador.",
                        "Salkantaypampa – Salkantay Pass (4,630 m) – Huayracmachay – Chaullay",
                        "• 05:00 AM: Sunrise breakfast and daypack preparation for the most challenging day of the expedition.\n• 06:00 AM: 3-hour switchback ascent along rocky slopes towards the highest point of the circuit.\n• 08:45 AM: Reaching the summit of Salkantay Pass (4,630 masl), breathtaking 360° panoramas of the Vilcabamba Mountain Range.\n• 09:30 AM: Commemorative photo shoot and traditional stone offering (Apacheta building).\n• 10:15 AM: 2-hour downhill hike over gravel and moraine terrain towards Huayracmachay.\n• 01:00 PM: Restorative hot lunch at Huayracmachay after crossing the Andean climatic divide.\n• 02:30 PM: Entering the subtropical cloud forest: dramatic ecosystem shift with waterfalls, native orchids, and tree ferns.\n• 05:30 PM: Arrival at the rural settlement of Chaullay (2,900 masl), campsite check-in with shower facilities.\n• 07:00 PM: Celebratory dinner marking the summit crossing followed by a well-deserved rest."
                    ),
                    new(
                        "Chaullay – Collpapampa – La Playa Sahuayaco – Hidroeléctrica – Aguas Calientes",
                        "• 06:30 AM: Desayuno con café orgánico de la selva cusqueña y frutas exóticas recién cosechadas.\n• 07:30 AM: Caminata de 5 horas a través del cañón de Santa Teresa, atravesando arroyos, puentes colgantes y plantaciones de café y maracuyá.\n• 11:30 AM: Visita interactiva a una cooperativa cafetalera en La Playa: recolección de granos, proceso de tostado artesanal y cata guiada.\n• 01:00 PM: Almuerzo campestre con comida típica de ceja de selva en La Playa Sahuayaco.\n• 02:30 PM: Transporte privado hacia la estación Hidroeléctrica.\n• 03:15 PM: Caminata escénica de 10 km siguiendo la línea del tren y el cañón del río Urubamba, rodeados por la flora y fauna del Parque Nacional Machu Picchu.\n• 05:45 PM: Arribo a Aguas Calientes (Machu Picchu Pueblo), check-in en hotel turístico con baño privado y agua caliente.\n• 07:30 PM: Cena a la carta en restaurante de Aguas Calientes y reunión de coordinación técnica con el guía para el día de Machu Picchu.",
                        "Chaullay – Collpapampa – La Playa – Hidroeléctrica – Aguas Calientes",
                        "• 06:30 AM: Breakfast featuring organic local jungle coffee and freshly harvested tropical fruits.\n• 07:30 AM: 5-hour scenic trek through the Santa Teresa canyon, crossing crystalline streams, suspension bridges, and granadilla fields.\n• 11:30 AM: Interactive visit to an artisan coffee plantation in La Playa: bean picking, traditional roasting, and coffee cupping.\n• 01:00 PM: Countryside lunch featuring fresh organic ingredients at La Playa Sahuayaco.\n• 02:30 PM: Private ground transfer to Hidroeléctrica railway outpost.\n• 03:15 PM: Scenic 10-km walk along the railway tracks bordered by the rushing Urubamba river and tropical wildlife.\n• 05:45 PM: Arrival at Aguas Calientes (Machu Picchu Town), check-in at chosen tourist hotel with private amenities.\n• 07:30 PM: À la carte dinner at local restaurant and final technical briefing with the guide for tomorrow's visit."
                    ),
                    new(
                        "Aguas Calientes – Santuario Histórico de Machu Picchu – Ollantaytambo – Cusco",
                        "• 05:30 AM: Desayuno buffet en el hotel de Aguas Calientes.\n• 06:00 AM: Abordaje del bus de ascenso ecológico Consettur hacia la puerta principal de la ciudadela inca (30 minutos).\n• 06:45 AM: Ingreso preferencial a Machu Picchu en el primer turno matutino para apreciar el amanecer y la disipación de la neblina sobre la montaña Huayna Picchu.\n• 07:30 AM: Tour guiado oficial completo de 2.5 horas recorriendo los templos principales: Templo del Cóndor, Casa del Guardián, Plaza Sagrada, Intihuatana y terrazas agrícolas.\n• 10:30 AM: Tiempo libre para recorrido personal, contemplación panorámica y caminata opcional al Puente Inca.\n• 12:30 PM: Descenso en bus hacia Aguas Calientes; tiempo libre para almorzar en el pueblo y visitar el mercado artesanal.\n• 04:22 PM: Tren turístico panorámico (Expedition / Inca Rail) de retorno a través del Valle Sagrado hasta la estación de Ollantaytambo.\n• 06:10 PM: Recepción en estación de tren y traslado en van turística privada hacia la ciudad del Cusco.\n• 08:30 PM: Llegada a la ciudad de Cusco y traslado directo a su hotel o Plaza Mayor, culminando la expedición Salkantay.",
                        "Aguas Calientes – Machu Picchu Citadel – Ollantaytambo – Cusco",
                        "• 05:30 AM: Buffet breakfast at the Aguas Calientes hotel.\n• 06:00 AM: Boarding the Consettur shuttle bus ascending to the main citadel entrance (30-minute scenic ride).\n• 06:45 AM: Early morning entry to Machu Picchu to experience sunrise as mist lifts over iconic Huayna Picchu mountain.\n• 07:30 AM: Comprehensive 2.5-hour official guided tour covering premier archaeological sectors: Temple of the Condor, Guardian's House, Sacred Plaza, Intihuatana, and agricultural terraces.\n• 10:30 AM: Free time for personal photography, peaceful contemplation, and optional walk to the Inca Drawbridge.\n• 12:30 PM: Shuttle bus descent back to Aguas Calientes for lunch at leisure and souvenir shopping at local craft markets.\n• 04:22 PM: Panoramic tourist train ride (Expedition / Inca Rail) winding through the Sacred Valley to Ollantaytambo station.\n• 06:10 PM: Station greeting in Ollantaytambo and private group transfer van back towards Cusco.\n• 08:30 PM: Drop-off at your hotel or the Plaza Mayor in Cusco, concluding an extraordinary and memorable trek."
                    ),
                ],
                [
                    ("SERVICE_MODALITY", [("SHARED", 0m), ("PRIVATE", 220m)]),
                    ("PASSENGER_TYPE", [("ADULT", 0m), ("STUDENT", -25m), ("CHILD", -60m)]),
                ],
                [
                    (
                        ["SERVICE_MODALITY:SHARED", "PASSENGER_TYPE:ADULT"],
                        new[] { (2, 3, 640m), (4, 6, 585m), (7, 12, 545m) }
                    ),
                    (
                        ["SERVICE_MODALITY:SHARED", "PASSENGER_TYPE:CHILD"],
                        new[] { (2, 3, 580m), (4, 6, 525m), (7, 12, 485m) }
                    ),
                    (["SERVICE_MODALITY:PRIVATE", "PASSENGER_TYPE:ADULT"], null),
                    (["SERVICE_MODALITY:PRIVATE", "PASSENGER_TYPE:CHILD"], null),
                    (["SERVICE_MODALITY:SHARED", "PASSENGER_TYPE:STUDENT"], null),
                ],
                NameEn: "Salkantay 5D/4N — Alternative Trek",
                DescriptionEn: "The premier alternative route to Machu Picchu across the majestic Salkantay glacier peak (6,271 m). Blends alpine passes, turquoise lakes, hot springs, and lush high jungle to the World Wonder."
            ),
            new(
                "Valle Sagrado + Machu Picchu 2D/1N",
                "Experiencia clásica por los tesoros arqueológicos del Valle Sagrado (Pisac y Ollantaytambo) conectando en tren panorámico hacia la mítica ciudadela inca de Machu Picchu con guiado oficial.",
                2,
                1,
                420m,
                [
                    new(
                        "Cusco – Mirador de Taray – Pisac – Ollantaytambo – Tren a Aguas Calientes",
                        "• 07:30 AM: Recojo en su hotel de Cusco para iniciar la travesía hacia el Valle Sagrado de los Incas.\n• 08:45 AM: Parada en el Mirador de Taray: vista panorámica del río Vilcanota y campos de maíz gigante.\n• 09:30 AM: Visita guiada al Parque Arqueológico de Pisac: andenerías monumentales, cementerio inca y reloj solar.\n• 11:30 AM: Recorrido por el tradicional mercado artesanal de Pisac con artesanos locales de platería y textiles.\n• 01:00 PM: Almuerzo buffet campestre en Urubamba con gastronomía novoandina gourmet.\n• 02:45 PM: Visita a la Fortaleza Viviente de Ollantaytambo: Templo del Sol y monolitos ciclópeos.\n• 04:36 PM: Abordaje del tren turístico panorámico con destino a Aguas Calientes (Machu Picchu Pueblo).\n• 06:30 PM: Recepción en la estación de tren de Aguas Calientes, traslado al hotel y charla preparatoria con el guía.",
                        "Cusco – Taray Viewpoint – Pisac – Ollantaytambo – Train to Aguas Calientes",
                        "• 07:30 AM: Hotel pickup in Cusco heading to the Sacred Valley of the Incas.\n• 08:45 AM: Stop at Taray Viewpoint: sweeping views over the Vilcanota River and cornfields.\n• 09:30 AM: Guided visit to Pisac Archaeological Park: agricultural terraces, ancient cemetery, and solar shrines.\n• 11:30 AM: Walk through Pisac's artisanal market meeting local silversmiths and textile weavers.\n• 01:00 PM: Gourmet buffet lunch in Urubamba featuring organic Andean specialties.\n• 02:45 PM: Exploration of Ollantaytambo Living Fortress: Sun Temple and cyclopean megaliths.\n• 04:36 PM: Boarding panoramic tourist train to Aguas Calientes (Machu Picchu Town).\n• 06:30 PM: Greeting at train station, hotel check-in, and briefing for tomorrow's visit."
                    ),
                    new(
                        "Aguas Calientes – Santuario de Machu Picchu – Ollantaytambo – Cusco",
                        "• 06:00 AM: Desayuno buffet en el hotel de Aguas Calientes.\n• 06:45 AM: Traslado en bus ecológico Consettur ascendiendo por el camino de Hiram Bingham (30 minutos).\n• 07:30 AM: Visita guiada oficial de 2.5 horas por los circuitos clásicos de Machu Picchu: Plaza Sagrada, Intihuatana, Templo del Sol y terrazas reales.\n• 10:30 AM: Tiempo libre para fotografías desde la Casa del Guardián y contemplación del paisaje.\n• 12:30 PM: Retorno en bus a Aguas Calientes y almuerzo libre en el boulevard gastronómico.\n• 03:20 PM: Tren de retorno a la estación de Ollantaytambo.\n• 05:15 PM: Recepción y traslado en transporte privado de regreso a Cusco.\n• 07:00 PM: Llegada a Cusco y traslado a su hotel.",
                        "Aguas Calientes – Machu Picchu Citadel – Ollantaytambo – Cusco",
                        "• 06:00 AM: Buffet breakfast at hotel in Aguas Calientes.\n• 06:45 AM: Shuttle bus ride up the Hiram Bingham switchbacks to Machu Picchu entrance.\n• 07:30 AM: Official 2.5-hour guided tour covering sacred sectors: Principal Temple, Intihuatana, and Sun Temple.\n• 10:30 AM: Free time for photography from Guardian's House and peaceful contemplation.\n• 12:30 PM: Bus ride back to Aguas Calientes for lunch at leisure.\n• 03:20 PM: Panoramic train ride back to Ollantaytambo station.\n• 05:15 PM: Reception and private transport transfer back to Cusco.\n• 07:00 PM: Arrival in Cusco and drop-off at your hotel."
                    ),
                ],
                [
                    ("SERVICE_MODALITY", [("SHARED", 0m), ("PRIVATE", 150m)]),
                    ("PASSENGER_TYPE", [("ADULT", 0m), ("CHILD", -50m)]),
                ],
                [
                    (
                        ["SERVICE_MODALITY:SHARED", "PASSENGER_TYPE:ADULT"],
                        new[] { (2, 4, 430m), (5, 10, 395m) }
                    ),
                    (
                        ["SERVICE_MODALITY:SHARED", "PASSENGER_TYPE:CHILD"],
                        new[] { (2, 4, 380m), (5, 10, 345m) }
                    ),
                    (["SERVICE_MODALITY:PRIVATE", "PASSENGER_TYPE:ADULT"], null),
                    (["SERVICE_MODALITY:PRIVATE", "PASSENGER_TYPE:CHILD"], null),
                ],
                NameEn: "Sacred Valley + Machu Picchu 2D/1N",
                DescriptionEn: "Classic tour through the archaeological treasures of the Sacred Valley (Pisac and Ollantaytambo) connecting via panoramic train to the Inca citadel of Machu Picchu."
            ),
            new(
                "Camino Inca Clásico 4D/3N — Grupo Compartido",
                "Los legendarios 44 km del Camino Inca original recorriendo antiguos caminos empedrados, pasos andinos de gran altura, bosques nubosos y ciudadelas incas hasta la Puerta del Sol.",
                4,
                3,
                780m,
                [
                    new(
                        "Cusco – Km 82 – Patallacta – Wayllabamba",
                        "• 05:30 AM: Recojo en su hotel en Cusco en transporte privado hacia Ollantaytambo y Km 82 (Piscacucho).\n• 08:30 AM: Control oficial de ingreso al Camino Inca, revisión de pasaportes y encuentro con porteadores y cocinero.\n• 09:15 AM: Inicio del trekking bordeando el río Urubamba con vista al nevado Verónica (Wakay Willka).\n• 12:30 PM: Almuerzo buffet caliente en Miskay con productos locales preparados por el chef de expedición.\n• 02:00 PM: Exploración guiada del complejo arqueológico de Patallacta (Llactapata) y andenerías incas.\n• 05:30 PM: Arribo al primer campamento en la comunidad de Wayllabamba (3,000 msnm).\n• 07:00 PM: Cena caliente nutritiva y descanso reparador para la jornada de montaña del día siguiente.",
                        "Cusco – Km 82 – Patallacta – Wayllabamba",
                        "• 05:30 AM: Hotel pickup in Cusco by private transport heading towards Ollantaytambo and Km 82 (Piscacucho).\n• 08:30 AM: Official Inca Trail checkpoint, passport verification and meet-and-greet with porters and camp chef.\n• 09:15 AM: Trek begins along the Urubamba River with majestic views of Mount Verónica (Wakay Willka).\n• 12:30 PM: Hot buffet lunch at Miskay featuring fresh local produce crafted by our expedition chef.\n• 02:00 PM: Guided exploration of the archaeological complex of Patallacta and extensive Inca agricultural terraces.\n• 05:30 PM: Arrival at our first campsite in the rural community of Wayllabamba (3,000 masl).\n• 07:00 PM: Wholesome hot dinner and rest preparing for the challenging mountain pass tomorrow."
                    ),
                    new(
                        "Wayllabamba – Paso Warmiwañusca (4,215 m) – Pacaymayo",
                        "• 05:00 AM: Despertar temprano con mate de coca caliente en las carpas.\n• 06:00 AM: Desayuno energético con avena, panqueques andinos y frutas frescas.\n• 06:45 AM: Inicio de la subida más exigente: caminata ascendente por el bosque nativo de queñuales y polylepis.\n• 09:30 AM: Parada de descanso e hidratación en Llulluchapampa (3,800 msnm) antes del paso cumbre.\n• 11:30 AM: Conquista del mítico Paso de la Mujer Muerta o Warmiwañusca (4,215 msnm), el punto más alto del Camino Inca.\n• 12:15 PM: Tiempo libre para fotografías panorámicas de la Cordillera de Vilcabamba y descanso en la cumbre.\n• 01:00 PM: Descenso empinado de 2 horas por escalinatas de piedra inca hacia el valle de Pacaymayo.\n• 02:30 PM: Almuerzo caliente tardío en el campamento de Pacaymayo (3,600 msnm).\n• 04:30 PM: Tarde libre de descanso muscular y relajación en el campamento.\n• 07:00 PM: Cena reconfortante y pernocte en Pacaymayo.",
                        "Wayllabamba – Dead Woman's Pass (4,215 m) – Pacaymayo",
                        "• 05:00 AM: Early morning wake-up with hot coca tea served at your tent.\n• 06:00 AM: Energy-rich breakfast with porridge, Andean pancakes, and fresh fruits.\n• 06:45 AM: Begin the most demanding ascent through native Polylepis cloud forest.\n• 09:30 AM: Rest and hydration stop at Llulluchapampa (3,800 masl) before the final pass climb.\n• 11:30 AM: Reaching the iconic Dead Woman's Pass (Warmiwañusca at 4,215 masl), the highest elevation of the classic route.\n• 12:15 PM: Celebration, scenic photography across the Vilcabamba peaks, and mountain rest.\n• 01:00 PM: Steep 2-hour descent along genuine Inca stone staircases towards the Pacaymayo valley.\n• 02:30 PM: Well-earned hot lunch at Pacaymayo campsite (3,600 masl).\n• 04:30 PM: Afternoon at leisure for muscle recovery and peaceful camp relaxation.\n• 07:00 PM: Nourishing dinner and overnight stay at Pacaymayo."
                    ),
                    new(
                        "Pacaymayo – Runkurakay – Sayacmarca – Phuyupatamarca – Wiñay Wayna",
                        "• 06:00 AM: Desayuno reconstituyente con café recién pasado y huevos revueltos.\n• 07:00 AM: Ascenso al sitio arqueológico semicircular de Runkurakay (3,760 msnm) y cruce del segundo paso (3,950 msnm).\n• 10:00 AM: Visita guiada a la ciudadela suspendida de Sayacmarca (3,625 msnm) accesible únicamente por una escalera de piedra.\n• 12:30 PM: Almuerzo en Chaquicocha con vista hacia el bosque nuboso y la cuenca amazónica.\n• 02:30 PM: Paso por Phuyupatamarca ('Pueblo en las Nubes'), complejo de fuentes litúrgicas y plataformas ceremoniales.\n• 05:00 PM: Descenso por más de 3,000 escalones incas hasta el espectacular campamento de Wiñay Wayna (2,650 msnm).\n• 06:00 PM: Visita al atardecer del sitio arqueológico de Wiñay Wayna ('Siempre Joven').\n• 07:30 PM: Cena de despedida con el equipo de porteadores y cocineros andinos.",
                        "Pacaymayo – Runkurakay – Sayacmarca – Phuyupatamarca – Wiñay Wayna",
                        "• 06:00 AM: Strengthening breakfast with fresh coffee and cooked eggs.\n• 07:00 AM: Climb to semicircular Runkurakay ruins (3,760 masl) and traverse the second mountain pass (3,950 masl).\n• 10:00 AM: Guided tour of the cliffside citadel of Sayacmarca (3,625 masl) perched atop a dramatic ridge.\n• 12:30 PM: Lunch at Chaquicocha overlooking the transition into the Amazonian cloud forest.\n• 02:30 PM: Exploring Phuyupatamarca ('Town in the Clouds') with its ancient ritual fountains and sacred terraces.\n• 05:00 PM: Descent via over 3,000 hand-carved Inca stone steps to Wiñay Wayna campsite (2,650 masl).\n• 06:00 PM: Sunset tour of Wiñay Wayna ('Forever Young') archaeological terraces.\n• 07:30 PM: Festive farewell dinner with our loyal team of Andean porters and chefs."
                    ),
                    new(
                        "Wiñay Wayna – Intipunku (Puerta del Sol) – Machu Picchu – Aguas Calientes – Cusco",
                        "• 04:30 AM: Desayuno temprano y control de salida en Wiñay Wayna.\n• 05:30 AM: Caminata mágica de 1.5 horas por el sendero plano de ceja de selva hacia Intipunku (Puerta del Sol).\n• 07:00 AM: Llegada a Intipunku: primera vista inolvidable y panorámica de Machu Picchu con los primeros rayos del sol.\n• 08:30 AM: Ingreso oficial a la ciudadela inca y recorrido guiado completo de 2.5 horas por los principales templos y palacios.\n• 11:30 AM: Tiempo libre para fotografías clásicas desde la Casa del Guardián y descanso.\n• 01:00 PM: Descenso en bus Consettur hacia el pueblo de Aguas Calientes para almuerzo de celebración.\n• 04:22 PM: Tren turístico Expedition / Inca Rail hacia Ollantaytambo.\n• 06:15 PM: Recepción en estación de tren y traslado privado de retorno hacia la ciudad del Cusco.\n• 08:30 PM: Llegada a Cusco y traslado directo a su hotel.",
                        "Wiñay Wayna – Sun Gate (Intipunku) – Machu Picchu – Aguas Calientes – Cusco",
                        "• 04:30 AM: Early morning breakfast and final checkpoint check-out at Wiñay Wayna.\n• 05:30 AM: 1.5-hour magical walk through high jungle trails towards Intipunku (Sun Gate).\n• 07:00 AM: Arrival at the Sun Gate: first breathtaking panoramic view of Machu Picchu illuminated by sunrise.\n• 08:30 AM: Official entry into the citadel and 2.5-hour comprehensive guided tour of major temples and sacred precincts.\n• 11:30 AM: Leisure time for iconic souvenir photos from the Guardian's House.\n• 01:00 PM: Consettur shuttle bus ride down to Aguas Calientes for celebratory lunch.\n• 04:22 PM: Scenic tourist train ride (Expedition / Inca Rail) back to Ollantaytambo station.\n• 06:15 PM: Greeting at Ollantaytambo station and private road transfer back to Cusco.\n• 08:30 PM: Arrival at Cusco and hotel drop-off concluding the legendary trek."
                    ),
                ],
                [
                    ("SERVICE_MODALITY", [("SHARED", 0m), ("PRIVATE", 250m)]),
                    ("PASSENGER_TYPE", [("ADULT", 0m), ("STUDENT", -40m), ("CHILD", -80m)]),
                ],
                [
                    (
                        ["SERVICE_MODALITY:SHARED", "PASSENGER_TYPE:ADULT"],
                        new[] { (4, 6, 780m), (7, 12, 720m) }
                    ),
                    (
                        ["SERVICE_MODALITY:SHARED", "PASSENGER_TYPE:CHILD"],
                        new[] { (4, 6, 700m), (7, 12, 640m) }
                    ),
                    (["SERVICE_MODALITY:PRIVATE", "PASSENGER_TYPE:ADULT"], null),
                ],
                NameEn: "Classic Inca Trail 4D/3N — Shared Group",
                DescriptionEn: "The legendary 44 km original Inca Trail traversing ancient stone paths, high alpine mountain passes, cloud forests, and sacred Inca citadels to the Sun Gate."
            ),
            new(
                "Choquequirao 4D/3N — La Cuna de Oro",
                "La imponente ciudadela hermana de Machu Picchu oculta en el Cañón del Río Apurímac: andenes ceremoniales, terrazas de las llamas del sol y trekking puro de aventura sin multitudes.",
                4,
                3,
                550m,
                [
                    new(
                        "Cusco – Cachora – Mirador de Capuliyoc – Chiquisca",
                        "• 05:30 AM: Salida desde Cusco en movilidad privada hacia el pintoresco poblado de San Pedro de Cachora (2,900 msnm).\n• 09:00 AM: Llegada a Capuliyoc (2,800 msnm), presentación del equipo de guías, arrieros y mulas de carga.\n• 09:30 AM: Mirador de Capuliyoc: primera vista panorámica impresionante al Cañón del Río Apurímac y los picos nevados Padreyoc.\n• 01:00 PM: Almuerzo campestre reparador en Chiquisca (1,930 msnm) preparado por nuestro cocinero andino.\n• 03:00 PM: Tarde libre de descanso, charla técnica sobre flora y fauna de la cuenca del Apurímac.\n• 07:00 PM: Cena caliente bajo el cielo estrellado y noche en campamento Chiquisca.",
                        "Cusco – Cachora – Capuliyoc Viewpoint – Chiquisca",
                        "• 05:30 AM: Departure from Cusco by private tourist transport towards San Pedro de Cachora.\n• 09:00 AM: Arrival at Capuliyoc viewpoint (2,800 masl), meeting our muleteers and support team.\n• 09:30 AM: Breathtaking views over the dramatic Apurímac Canyon and snowy Padreyoc peaks.\n• 01:00 PM: Countryside lunch at Chiquisca (1,930 masl) prepared by our expedition chef.\n• 03:00 PM: Relaxing afternoon and briefing on regional wildlife and ecological zones.\n• 07:00 PM: Hot dinner under the stars and overnight at Chiquisca camp."
                    ),
                    new(
                        "Chiquisca – Playa Rosalina – Marampata – Choquequirao",
                        "• 05:00 AM: Desayuno temprano para evitar el calor intenso del fondo del cañón.\n• 06:00 AM: Descenso hacia Playa Rosalina (1,500 msnm) y cruce del impresionante puente colgante sobre el caudaloso Río Apurímac.\n• 07:30 AM: Ascenso sostenido y serpenteante por el sendero hacia la aldea de Santa Rosa y Marampata (2,850 msnm).\n• 12:30 PM: Almuerzo energético en Marampata con vista frontal a los andenes de Choquequirao.\n• 02:30 PM: Caminata suave de 1.5 horas hacia el Parque Arqueológico de Choquequirao.\n• 04:30 PM: Primer contacto visual y atardecer mágico sobre la Plaza Principal de Choquequirao.\n• 07:00 PM: Cena caliente y pernocte en el campamento oficial de Choquequirao.",
                        "Chiquisca – Playa Rosalina – Marampata – Choquequirao",
                        "• 05:00 AM: Early breakfast to beat the canyon heat.\n• 06:00 AM: Descent to Playa Rosalina (1,500 masl) and crossing the suspension bridge over Apurímac River.\n• 07:30 AM: Steady scenic climb via zig-zag trail up to Marampata ridge hamlet (2,850 masl).\n• 12:30 PM: Hearty mountain lunch in Marampata with frontal vistas of Choquequirao terraces.\n• 02:30 PM: Gentle 1.5-hour trek to Choquequirao Archaeological Complex.\n• 04:30 PM: First glimpse and sunset over the Main Sacred Plaza of Choquequirao.\n• 07:00 PM: Hot dinner and overnight at the official Choquequirao campsite."
                    ),
                    new(
                        "Exploración Completa de Choquequirao – Terrazas de las Llamas – Chiquisca",
                        "• 06:00 AM: Desayuno al pie de la ciudadela inca.\n• 07:00 AM: Guiado arqueológico integral: Sector Ceremonial, Usnu sagrado, Talleres, Templo de los Sacerdotes y las famosas Terrazas de las Llamas del Sol con mosaicos de piedra blanca.\n• 11:30 AM: Retorno al campamento para refrigerio y preparación del equipo.\n• 01:00 PM: Almuerzo en Marampata antes de iniciar el descenso hacia el cañón.\n• 02:30 PM: Descenso panorámico por el bosque seco interandino hacia el río Apurímac.\n• 05:30 PM: Arribo a Chiquisca, descanso en campamento y noche de confraternidad con el equipo de arrieros.",
                        "Choquequirao In-Depth Tour – Terraces of the Sun Llamas – Chiquisca",
                        "• 06:00 AM: Breakfast at the foot of the Inca sanctuary.\n• 07:00 AM: In-depth archaeological guided tour: Ceremonial Sector, sacred Usnu platform, Priests' Quarters, and the world-famous Terraces of the White Llamas.\n• 11:30 AM: Return to camp for refreshment and daypack packing.\n• 01:00 PM: Lunch in Marampata before starting the canyon descent.\n• 02:30 PM: Panoramic descent through inter-Andean forest down to the river.\n• 05:30 PM: Arrival at Chiquisca camp and evening relaxation with the crew."
                    ),
                    new(
                        "Chiquisca – Mirador de Capuliyoc – Cachora – Termas de Conoc – Cusco",
                        "• 05:30 AM: Desayuno nutritivo al amanecer.\n• 06:30 AM: Ascenso final de 3 horas por la ladera hacia el mirador de Capuliyoc.\n• 10:00 AM: Coronación del ascenso en Capuliyoc, despedida y agradecimiento a los arrieros locales.\n• 11:00 AM: Traslado en transporte privado hacia los Baños Termales medicinales de Conoc.\n• 12:30 PM: Tiempo de relajación en aguas termales y almuerzo tradicional a orillas del río.\n• 03:30 PM: Viaje de retorno en bus privado hacia Cusco.\n• 07:00 PM: Llegada a la ciudad imperial de Cusco y traslado a sus respectivos hoteles.",
                        "Chiquisca – Capuliyoc Viewpoint – Cachora – Conoc Hot Springs – Cusco",
                        "• 05:30 AM: Nutritious breakfast at sunrise.\n• 06:30 AM: Final 3-hour switchback ascent towards Capuliyoc viewpoint.\n• 10:00 AM: Arrival at Capuliyoc, farewell and appreciation for local horsemen.\n• 11:00 AM: Private vehicle transfer towards the therapeutic hot springs of Conoc.\n• 12:30 PM: Soaking in natural thermal pools followed by riverside traditional lunch.\n• 03:30 PM: Return drive across the highlands to Cusco.\n• 07:00 PM: Arrival in imperial Cusco and transfer to your respective hotels."
                    ),
                ],
                [
                    ("SERVICE_MODALITY", [("SHARED", 0m), ("PRIVATE", 180m)]),
                    ("PASSENGER_TYPE", [("ADULT", 0m), ("STUDENT", -30m), ("CHILD", -70m)]),
                ],
                [
                    (
                        ["SERVICE_MODALITY:SHARED", "PASSENGER_TYPE:ADULT"],
                        new[] { (2, 4, 550m), (5, 10, 490m) }
                    ),
                    (
                        ["SERVICE_MODALITY:SHARED", "PASSENGER_TYPE:CHILD"],
                        new[] { (2, 4, 480m), (5, 10, 420m) }
                    ),
                    (["SERVICE_MODALITY:PRIVATE", "PASSENGER_TYPE:ADULT"], null),
                    (["SERVICE_MODALITY:PRIVATE", "PASSENGER_TYPE:CHILD"], null),
                ],
                NameEn: "Choquequirao 4D/3N — The Golden Cradle",
                DescriptionEn: "The majestic sister citadel of Machu Picchu hidden deep within the Apurímac Canyon: ceremonial terraces, stone llama mosaics, and pristine wilderness trek."
            ),
            new(
                "City Tour Cusco Medio Día",
                "Koricancha, Sacsayhuamán, Qenqo, Puka Pukara y Tambomachay en una tarde con guía oficial.",
                1,
                0,
                35m,
                [
                    new(
                        "Cusco arqueológico",
                        "Cuatro sitios incas + Koricancha, de 1 pm a 6:30 pm.",
                        "Archaeological Cusco",
                        "Four Inca ruins + Koricancha temple, from 1:00 PM to 6:30 PM."
                    ),
                ],
                [
                    ("SERVICE_MODALITY", [("SHARED", 0m), ("PRIVATE", 45m)]),
                    ("PASSENGER_TYPE", [("ADULT", 0m), ("CHILD", -10m)]),
                ],
                [
                    (
                        ["SERVICE_MODALITY:SHARED", "PASSENGER_TYPE:ADULT"],
                        new[] { (2, 6, 35m), (7, 15, 29m) }
                    ),
                    (["SERVICE_MODALITY:PRIVATE", "PASSENGER_TYPE:ADULT"], null),
                ],
                NameEn: "Cusco Half-Day City Tour",
                DescriptionEn: "Koricancha, Sacsayhuamán, Qenqo, Puka Pukara and Tambomachay in one afternoon with an official tour guide."
            ),
            new(
                "Laguna Humantay Full Day",
                "Laguna turquesa a 4,200 msnm con desayuno en Mollepata y almuerzo de retorno incluidos.",
                1,
                0,
                45m,
                [
                    new(
                        "Cusco – Mollepata – Humantay",
                        "Salida 4 am, caminata 1.5 h, fotos y retorno a Cusco 6 pm.",
                        "Cusco – Mollepata – Humantay Lake",
                        "Departure 4:00 AM, 1.5-hour hike, panoramic photos, and return to Cusco by 6:00 PM."
                    ),
                ],
                [
                    ("SERVICE_MODALITY", [("SHARED", 0m), ("PRIVATE", 70m)]),
                    ("PASSENGER_TYPE", [("ADULT", 0m), ("STUDENT", -8m)]),
                ],
                [
                    (
                        ["SERVICE_MODALITY:SHARED", "PASSENGER_TYPE:ADULT"],
                        new[] { (2, 6, 45m), (7, 15, 38m) }
                    ),
                    (["SERVICE_MODALITY:PRIVATE", "PASSENGER_TYPE:ADULT"], null),
                ],
                NameEn: "Humantay Lake Full Day",
                DescriptionEn: "Turquoise glacial lake at 4,200 masl including Andean breakfast in Mollepata and return buffet lunch."
            ),
            new(
                "Montaña de 7 Colores Full Day",
                "Vinicunca a 5,036 msnm: caminata al mirador, valle rojo opcional y box lunch andino.",
                1,
                0,
                45m,
                [
                    new(
                        "Cusco – Vinicunca",
                        "Salida 4 am, 2 h de caminata, mirador y retorno a Cusco 5 pm.",
                        "Cusco – Vinicunca (Rainbow Mountain)",
                        "Departure 4:00 AM, 2-hour mountain hike, summit viewpoint, and return to Cusco by 5:00 PM."
                    ),
                ],
                [
                    ("SERVICE_MODALITY", [("SHARED", 0m), ("PRIVATE", 70m)]),
                    ("NATIONALITY_TYPE", [("FOREIGN", 0m), ("NATIONAL", -10m)]),
                ],
                [
                    (
                        ["SERVICE_MODALITY:SHARED", "NATIONALITY_TYPE:FOREIGN"],
                        new[] { (2, 6, 45m), (7, 15, 38m) }
                    ),
                    (["SERVICE_MODALITY:PRIVATE", "NATIONALITY_TYPE:FOREIGN"], null),
                ],
                NameEn: "Rainbow Mountain Full Day",
                DescriptionEn: "Vinicunca at 5,036 masl: hike to viewpoint, optional Red Valley extension, and Andean trail box lunch."
            ),
            new(
                "Machu Picchu Full Day en Tren",
                "El clásico de un día: tren Expedition, bus de subida y guiado de 2.5 h con retorno nocturno.",
                1,
                0,
                290m,
                [
                    new(
                        "Cusco – Machu Picchu – Cusco",
                        "Tren 4 am, ciudadela 9 am–12 m, retorno a Cusco 9 pm.",
                        "Cusco – Machu Picchu Citadel – Cusco",
                        "Scenic train 4:00 AM, citadel visit 9:00 AM–12:00 PM, return train to Cusco arriving 9:00 PM."
                    ),
                ],
                [
                    ("SERVICE_MODALITY", [("SHARED", 0m), ("PRIVATE", 120m)]),
                    ("PASSENGER_TYPE", [("ADULT", 0m), ("CHILD", -40m)]),
                ],
                [
                    (
                        ["SERVICE_MODALITY:SHARED", "PASSENGER_TYPE:ADULT"],
                        new[] { (2, 4, 295m), (5, 10, 275m) }
                    ),
                    (["SERVICE_MODALITY:PRIVATE", "PASSENGER_TYPE:ADULT"], null),
                ],
                NameEn: "Machu Picchu Full Day by Train",
                DescriptionEn: "Classic day tour: scenic Expedition train, Consettur bus ride, and 2.5-hour guided tour with evening return."
            ),
        };

        var ids = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in tours)
        {
            var tourId = await FindTranslatedIdAsync(CatalogEntityTypes.Tour, t.Name, ct);
            if (tourId is null)
            {
                var tour = new Tour(t.Days, t.Nights);
                db.Set<Tour>().Add(tour);
                await db.SaveChangesAsync(ct);
                await translationSync.UpsertAdminLocaleAsync(
                    CatalogEntityTypes.Tour,
                    tour.Id,
                    TranslationFieldValues.NameDescription(t.Name, t.Description),
                    ct
                );
                tourId = tour.Id;
            }

            var tid = tourId.Value;
            ids[t.Name] = tid;

            if (!string.IsNullOrWhiteSpace(t.NameEn))
            {
                var hasEnName = await db.Set<EntityTranslation>()
                    .AnyAsync(
                        x =>
                            x.EntityType == CatalogEntityTypes.Tour
                            && x.EntityId == tid
                            && x.Locale == "en"
                            && x.Field == "name",
                        ct
                    );
                if (!hasEnName)
                    await UpsertTranslationAsync(
                        CatalogEntityTypes.Tour,
                        tid,
                        "en",
                        "name",
                        t.NameEn,
                        ct
                    );
            }

            if (!string.IsNullOrWhiteSpace(t.DescriptionEn))
            {
                var hasEnDesc = await db.Set<EntityTranslation>()
                    .AnyAsync(
                        x =>
                            x.EntityType == CatalogEntityTypes.Tour
                            && x.EntityId == tid
                            && x.Locale == "en"
                            && x.Field == "description",
                        ct
                    );
                if (!hasEnDesc)
                    await UpsertTranslationAsync(
                        CatalogEntityTypes.Tour,
                        tid,
                        "en",
                        "description",
                        t.DescriptionEn,
                        ct
                    );
            }

            for (var day = 1; day <= t.Itinerary.Length; day++)
            {
                var leg = await db.Set<Itinerary>()
                    .FirstOrDefaultAsync(x => x.TourId == tid && x.DayNumber == day, ct);
                if (leg is null)
                {
                    leg = new Itinerary(tid, day);
                    db.Set<Itinerary>().Add(leg);
                    await db.SaveChangesAsync(ct);

                    var item = t.Itinerary[day - 1];

                    await translationSync.UpsertAdminLocaleAsync(
                        CatalogEntityTypes.Itinerary,
                        leg.Id,
                        TranslationFieldValues.TitleDescription(item.Title, item.Description),
                        ct
                    );

                    if (!string.IsNullOrWhiteSpace(item.TitleEn))
                        await UpsertTranslationAsync(
                            CatalogEntityTypes.Itinerary,
                            leg.Id,
                            "en",
                            "title",
                            item.TitleEn,
                            ct
                        );
                    if (!string.IsNullOrWhiteSpace(item.DescriptionEn))
                        await UpsertTranslationAsync(
                            CatalogEntityTypes.Itinerary,
                            leg.Id,
                            "en",
                            "description",
                            item.DescriptionEn,
                            ct
                        );
                }
            }

            if (!await db.Set<TourTariff>().AnyAsync(x => x.TourId == tid, ct))
            {
                var created = await AddTariffAsync(tid, t.BasePrice, usdId, t.Axes, ct);
                await db.SaveChangesAsync(ct);
                foreach (var (combo, tiers) in t.Variants)
                {
                    var combination = combo
                        .Select(k => created.TryGetValue(k, out var v) ? v : null)
                        .Where(v => v is not null)
                        .Cast<TourAttributeValue>()
                        .ToList();
                    if (combination.Count != combo.Length)
                        continue;
                    AddVariant(tid, combination, tiers);
                }

                await db.SaveChangesAsync(ct);
            }

            await db.SaveChangesAsync(ct);
        }

        return ids;
    }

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
        var axisIndex = 0;
        foreach (var axis in axes)
        {
            var attribute = await db.Set<VariantAttribute>()
                .FirstOrDefaultAsync(x => x.Code == axis.Attribute, ct);
            if (attribute is null)
            {
                logger.LogWarning("Seeder {Name}: sin eje '{Axis}'.", Name, axis.Attribute);
                continue;
            }

            var line = new TourAttributeLine(tourId, attribute.Id, sortOrder: axisIndex);
            db.Set<TourAttributeLine>().Add(line);
            await db.SaveChangesAsync(ct);

            foreach (var (valueCode, extra) in axis.Values)
            {
                var catalogValue = await db.Set<VariantAttributeValue>()
                    .FirstOrDefaultAsync(
                        x => x.VariantAttributeId == attribute.Id && x.Code == valueCode,
                        ct
                    );
                if (catalogValue is null)
                    continue;
                var tourValue = new TourAttributeValue(line.Id, catalogValue.Id, extra);
                db.Set<TourAttributeValue>().Add(tourValue);
                await db.SaveChangesAsync(ct);
                created[$"{axis.Attribute}:{valueCode}"] = tourValue;
            }

            axisIndex++;
        }

        return created;
    }

    private void AddVariant(
        Guid tourId,
        IReadOnlyList<TourAttributeValue> combination,
        (int Min, int Max, decimal Price)[]? tiers
    )
    {
        if (combination.Count == 0)
            return;
        var variant = new TourVariant(tourId, [.. combination.Select(x => x.Id)]);
        db.Set<TourVariant>().Add(variant);
        foreach (var value in combination)
        {
            var line =
                db.Set<TourAttributeLine>()
                    .Local.FirstOrDefault(x => x.Id == value.TourAttributeLineId)
                ?? db.Set<TourAttributeLine>().First(x => x.Id == value.TourAttributeLineId);
            db.Set<TourVariantValue>()
                .Add(new TourVariantValue(variant.Id, value.Id, line.VariantAttributeId));
        }

        if (tiers is null)
            return;
        foreach (var (minPax, maxPax, pricePerPax) in tiers)
            db.Set<VariantPriceTier>()
                .Add(new VariantPriceTier(variant.Id, minPax, maxPax, pricePerPax));
    }

    // ------------------------------------------------------------------ costos y salidas

    private async Task SeedItineraryCostsAsync(
        Dictionary<string, Guid> tours,
        Dictionary<string, Guid> services,
        Dictionary<string, Guid> suppliers,
        Guid penId,
        Guid usdId,
        CancellationToken ct
    )
    {
        var rows = new (
            string Tour,
            int Day,
            string Service,
            string? Supplier,
            string Unit,
            decimal Qty,
            decimal? Price,
            string? Cur
        )[]
        {
            (
                "Salkantay 5D/4N — Trek Alternativo",
                1,
                "Guía oficial de turismo (día)",
                "Juan Mamani",
                "PER_PERSON",
                1m,
                180m,
                "PEN"
            ),
            (
                "Salkantay 5D/4N — Trek Alternativo",
                1,
                "Traslado turístico privado",
                "Cusco Vans EIRL",
                "PER_VEHICLE_TRIP",
                1m,
                60m,
                "USD"
            ),
            (
                "Salkantay 5D/4N — Trek Alternativo",
                2,
                "Guía oficial de turismo (día)",
                "Juan Mamani",
                "PER_PERSON",
                1m,
                180m,
                "PEN"
            ),
            (
                "Valle Sagrado + Machu Picchu 2D/1N",
                1,
                "Guía oficial de turismo (día)",
                "María Huamán",
                "PER_PERSON",
                1m,
                150m,
                "PEN"
            ),
            (
                "Valle Sagrado + Machu Picchu 2D/1N",
                1,
                "Almuerzo turístico en el Valle",
                "Pachapapa Restaurante",
                "PER_PERSON",
                1m,
                45m,
                "PEN"
            ),
            (
                "Valle Sagrado + Machu Picchu 2D/1N",
                2,
                "Tren Expedition ida y vuelta",
                "Tren Andino SAC",
                "PER_PERSON",
                1m,
                118m,
                "USD"
            ),
            (
                "City Tour Cusco Medio Día",
                1,
                "Guía oficial de turismo (día)",
                "Alex Rivera",
                "PER_PERSON",
                1m,
                90m,
                "PEN"
            ),
            (
                "City Tour Cusco Medio Día",
                1,
                "Traslado turístico privado",
                "Andean Roads SAC",
                "PER_VEHICLE_TRIP",
                1m,
                55m,
                "USD"
            ),
            (
                "Laguna Humantay Full Day",
                1,
                "Desayuno andino",
                "Café Ayllu",
                "PER_PERSON",
                1m,
                18m,
                "PEN"
            ),
            (
                "Laguna Humantay Full Day",
                1,
                "Guía oficial de turismo (día)",
                "María Huamán",
                "PER_PERSON",
                1m,
                150m,
                "PEN"
            ),
            (
                "Montaña de 7 Colores Full Day",
                1,
                "Guía oficial de turismo (día)",
                "Juan Mamani",
                "PER_PERSON",
                1m,
                150m,
                "PEN"
            ),
            (
                "Machu Picchu Full Day en Tren",
                1,
                "Tren Expedition ida y vuelta",
                "Tren Andino SAC",
                "PER_PERSON",
                1m,
                118m,
                "USD"
            ),
            (
                "Machu Picchu Full Day en Tren",
                1,
                "Entrada a Machu Picchu (circuito 2)",
                "Boletos Inka SAC",
                "PER_PERSON",
                1m,
                152m,
                "PEN"
            ),
            (
                "Machu Picchu Full Day en Tren",
                1,
                "Guía oficial de turismo (día)",
                "Alex Rivera",
                "PER_PERSON",
                1m,
                200m,
                "PEN"
            ),
        };

        foreach (var (tourName, day, serviceName, supplierName, unit, qty, price, cur) in rows)
        {
            if (!tours.TryGetValue(tourName, out var tourId))
                continue;
            if (!services.TryGetValue(serviceName, out var serviceId))
                continue;
            Guid? supplierId = null;
            if (supplierName is not null)
            {
                if (!suppliers.TryGetValue(supplierName, out var sid))
                    continue;
                supplierId = sid;
            }

            var itinerary = await db.Set<Itinerary>()
                .FirstOrDefaultAsync(x => x.TourId == tourId && x.DayNumber == day, ct);
            if (itinerary is null)
                continue;
            var exists = await db.Set<ItineraryCost>()
                .AnyAsync(
                    x =>
                        x.ItineraryId == itinerary.Id
                        && x.ServiceId == serviceId
                        && x.SupplierId == supplierId,
                    ct
                );
            if (exists)
                continue;

            Guid? currencyId = cur switch
            {
                "PEN" => penId,
                "USD" => usdId,
                _ => null,
            };
            db.Set<ItineraryCost>()
                .Add(
                    new ItineraryCost(
                        itinerary.Id,
                        serviceId,
                        supplierId,
                        unit,
                        qty,
                        price,
                        currencyId
                    )
                );
        }

        await db.SaveChangesAsync(ct);
    }

    private async Task SeedTourImagesAsync(Dictionary<string, Guid> tours, CancellationToken ct)
    {
        // Hotlink a Wikimedia Commons (URLs verificadas con HEAD 200 image/jpeg):
        // R2 no está configurado en dev y TourImage solo exige Url no vacía.
        // Dos fotos por tour (portada + extra), con el nombre de archivo como
        // clave de idempotencia para no duplicar en reintentos.
        var byTour = new (string Tour, (string File, string Alt)[] Images)[]
        {
            (
                "Salkantay 5D/4N — Trek Alternativo",
                [
                    (
                        "Peru_-_Salkantay_Trek_015.jpg",
                        "Primera vista del nevado Salkantay en la ruta"
                    ),
                    (
                        "Machu_Picchu_from_Salkantay_Trek.jpg",
                        "Machu Picchu desde el tramo final del Salkantay"
                    ),
                ]
            ),
            (
                "Valle Sagrado + Machu Picchu 2D/1N",
                [
                    ("Andenerias_de_Pisac.jpg", "Andenes incas de Pisac en el Valle Sagrado"),
                    ("Mercado_Artesanal_de_Pisac.jpg", "Fachada del mercado artesanal de Pisac"),
                ]
            ),
            (
                "City Tour Cusco Medio Día",
                [
                    ("Sacsayhuaman.jpg", "Muros megalíticos de Sacsayhuamán"),
                    ("Cusco_Plaza_de_Armas.jpg", "Plaza de Armas del Cusco"),
                ]
            ),
            (
                "Laguna Humantay Full Day",
                [
                    ("Humantay_Lake_2025.jpg", "Laguna Humantay turquesa al pie del glaciar"),
                    ("Humantay_Lake.jpg", "Vista panorámica de la laguna Humantay"),
                ]
            ),
            (
                "Montaña de 7 Colores Full Day",
                [
                    ("Rainbow_Mountain.jpg", "Franjas minerales de Vinicunca"),
                    ("7_colors_mountain.jpg", "Ladera de siete colores"),
                ]
            ),
            (
                "Machu Picchu Full Day en Tren",
                [
                    ("Tren_a_Machu_Picchu.jpg", "Ruta del tren junto al río Urubamba"),
                    ("Machu_Picchu_022.jpg", "Ciudadela de Machu Picchu entre montañas"),
                ]
            ),
            (
                "Choquequirao 4D/3N — La Cuna de Oro",
                [
                    (
                        "Choquequirao_complex.jpg",
                        "Vista panorámica del complejo arqueológico de Choquequirao"
                    ),
                    (
                        "Choquequirao_Lamas.jpg",
                        "Terrazas de las Llamas del Sol con mosaicos de piedra blanca"
                    ),
                ]
            ),
            (
                "Camino Inca Clásico 4D/3N — Grupo Compartido",
                [
                    ("Winay_Wayna_Inca_Trail.jpg", "Andenerías incas y ruinas de Wiñay Wayna"),
                    (
                        "Intipunku_Machu_Picchu.jpg",
                        "Machu Picchu visto desde Intipunku (Puerta del Sol)"
                    ),
                ]
            ),
        };

        var urls = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Peru_-_Salkantay_Trek_015.jpg"] =
                "https://thumb.wikimedia.org/wikipedia/commons/thumb/4/41/Peru_-_Salkantay_Trek_015_-_first_vew_of_Salkantay_%287339775300%29.jpg/1280px-Peru_-_Salkantay_Trek_015_-_first_vew_of_Salkantay_%287339775300%29.jpg",
            ["Machu_Picchu_from_Salkantay_Trek.jpg"] =
                "https://thumb.wikimedia.org/wikipedia/commons/thumb/f/f8/Machu_Picchu_from_Salkantay_Trek.jpg/1280px-Machu_Picchu_from_Salkantay_Trek.jpg",
            ["Andenerias_de_Pisac.jpg"] =
                "https://thumb.wikimedia.org/wikipedia/commons/thumb/e/e8/Andenerias_de_Pisac_Oct_2021.jpg/1280px-Andenerias_de_Pisac_Oct_2021.jpg",
            ["Mercado_Artesanal_de_Pisac.jpg"] =
                "https://thumb.wikimedia.org/wikipedia/commons/thumb/8/8f/Facade_of_the_Mercado_Artesanal_de_Pisac_in_Cusco%2C_Peru.jpg/1280px-Facade_of_the_Mercado_Artesanal_de_Pisac_in_Cusco%2C_Peru.jpg",
            ["Sacsayhuaman.jpg"] =
                "https://thumb.wikimedia.org/wikipedia/commons/thumb/3/3b/009_1568_Sacsayhuam%C3%A1n_-_Peru.jpg/1280px-009_1568_Sacsayhuam%C3%A1n_-_Peru.jpg",
            ["Cusco_Plaza_de_Armas.jpg"] =
                "https://thumb.wikimedia.org/wikipedia/commons/thumb/8/80/00_1566_Cusco_-_Plaza_de_Armas.jpg/1280px-00_1566_Cusco_-_Plaza_de_Armas.jpg",
            ["Humantay_Lake_2025.jpg"] =
                "https://thumb.wikimedia.org/wikipedia/commons/thumb/b/b7/Humantay_Lake_2025.jpg/1280px-Humantay_Lake_2025.jpg",
            ["Humantay_Lake.jpg"] =
                "https://thumb.wikimedia.org/wikipedia/commons/thumb/f/f4/Humantay_Lake.jpg/1280px-Humantay_Lake.jpg",
            ["Rainbow_Mountain.jpg"] =
                "https://thumb.wikimedia.org/wikipedia/commons/thumb/4/40/10.26_Rainbow_Mountain-18.jpg/1280px-10.26_Rainbow_Mountain-18.jpg",
            ["7_colors_mountain.jpg"] =
                "https://upload.wikimedia.org/wikipedia/commons/8/8d/7_colors_mountain.jpg",
            ["Tren_a_Machu_Picchu.jpg"] =
                "https://thumb.wikimedia.org/wikipedia/commons/thumb/a/ae/Hillside_outpost_seen_from_train_to_Machu_Picchu.jpg/1280px-Hillside_outpost_seen_from_train_to_Machu_Picchu.jpg",
            ["Machu_Picchu_022.jpg"] =
                "https://thumb.wikimedia.org/wikipedia/commons/thumb/8/80/Machu_Picchu_022.jpg/1280px-Machu_Picchu_022.jpg",
            ["Choquequirao_complex.jpg"] =
                "https://thumb.wikimedia.org/wikipedia/commons/thumb/1/14/Choquequirao_complex.jpg/1280px-Choquequirao_complex.jpg",
            ["Choquequirao_Lamas.jpg"] =
                "https://thumb.wikimedia.org/wikipedia/commons/thumb/c/cf/Choquequirao_-_Lamas.jpg/1280px-Choquequirao_-_Lamas.jpg",
            ["Winay_Wayna_Inca_Trail.jpg"] =
                "https://thumb.wikimedia.org/wikipedia/commons/thumb/1/17/Wi%C3%B1ay_Wayna_%288079633391%29.jpg/1280px-Wi%C3%B1ay_Wayna_%288079633391%29.jpg",
            ["Intipunku_Machu_Picchu.jpg"] =
                "https://thumb.wikimedia.org/wikipedia/commons/thumb/e/e0/Machu_Picchu%2C_Peru_-_panoramio_%2860%29.jpg/1280px-Machu_Picchu%2C_Peru_-_panoramio_%2860%29.jpg",
        };

        var wantedTourIds = byTour
            .Select(t => tours.TryGetValue(t.Tour, out var id) ? (Guid?)id : null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToList();
        var existing = await db.Set<TourImage>()
            .Where(x => wantedTourIds.Contains(x.TourId))
            .ToListAsync(ct);
        // Limpieza de mis placeholders v1 (Unsplash sin verificar).
        foreach (var stale in existing.Where(x => x.File.FileName == "cover.jpg").ToList())
        {
            db.Set<TourImage>().Remove(stale);
            existing.Remove(stale);
        }

        await db.SaveChangesAsync(ct);

        foreach (var (tourName, images) in byTour)
        {
            if (!tours.TryGetValue(tourName, out var tourId))
                continue;
            var sort = existing.Count(x => x.TourId == tourId);
            foreach (var (file, alt) in images)
            {
                if (!urls.TryGetValue(file, out var url))
                    continue;
                if (existing.Any(x => x.TourId == tourId && x.File.FileName == file))
                    continue;
                var image = new TourImage(
                    tourId,
                    new Storage.Domain.ValueObjects.StoredFile(url, file, "image/jpeg"),
                    sort
                );
                db.Set<TourImage>().Add(image);
                existing.Add(image);
                if (!existing.Any(x => x.TourId == tourId && x.IsCover && x != image))
                    image.MarkAsCover();
                sort++;
                await db.SaveChangesAsync(ct);
                await translationSync.UpsertAdminLocaleAsync(
                    CatalogEntityTypes.TourImage,
                    image.Id,
                    TranslationFieldValues.NameDescription($"Foto {sort}", alt),
                    ct
                );
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private async Task SeedTourServicesAsync(
        Dictionary<string, Guid> tours,
        Dictionary<string, Guid> services,
        CancellationToken ct
    )
    {
        var specs = new (
            string TourName,
            (string ServiceName, bool IsIncluded, int SortOrder, bool IsOptional)[] Links
        )[]
        {
            (
                "Salkantay 5D/4N — Trek Alternativo",
                [
                    ("Guía oficial de turismo (día)", true, 1, false),
                    ("Traslado turístico privado", true, 2, false),
                    ("Tren Expedition ida y vuelta", true, 3, false),
                    ("Entrada a Machu Picchu (circuito 2)", true, 4, false),
                    ("Desayuno andino", true, 5, false),
                    ("Noche de hotel en Aguas Calientes", true, 6, false),
                    ("Equipo de trekking (bastones + sleeping)", false, 1, true),
                    (
                        "Carpa individual / Suplemento habitación simple (Single Traveler)",
                        false,
                        2,
                        true
                    ),
                    (
                        "Alquiler de caballo de auxilio y arriero (emergencia familiar)",
                        false,
                        3,
                        true
                    ),
                ]
            ),
            (
                "Valle Sagrado + Machu Picchu 2D/1N",
                [
                    ("Guía oficial de turismo (día)", true, 1, false),
                    ("Traslado turístico privado", true, 2, false),
                    ("Tren Expedition ida y vuelta", true, 3, false),
                    ("Entrada a Machu Picchu (circuito 2)", true, 4, false),
                    ("Boleto turístico del Cusco (BTC)", true, 5, false),
                    ("Almuerzo turístico en el Valle", true, 6, false),
                    ("Noche de hotel en Aguas Calientes", true, 7, false),
                    ("Cena buffet con show folclórico", false, 1, true),
                ]
            ),
            (
                "Camino Inca Clásico 4D/3N — Grupo Compartido",
                [
                    ("Guía oficial de turismo (día)", true, 1, false),
                    ("Traslado turístico privado", true, 2, false),
                    ("Tren Expedition ida y vuelta", true, 3, false),
                    ("Entrada a Machu Picchu (circuito 2)", true, 4, false),
                    ("Desayuno andino", true, 5, false),
                    ("Equipo de trekking (bastones + sleeping)", false, 1, true),
                ]
            ),
            (
                "Choquequirao 4D/3N — La Cuna de Oro",
                [
                    ("Guía oficial de turismo (día)", true, 1, false),
                    ("Traslado turístico privado", true, 2, false),
                    ("Desayuno andino", true, 3, false),
                    ("Equipo de trekking (bastones + sleeping)", false, 1, true),
                    (
                        "Carpa individual / Suplemento habitación simple (Single Traveler)",
                        false,
                        2,
                        true
                    ),
                ]
            ),
        };

        foreach (var (tourName, links) in specs)
        {
            if (!tours.TryGetValue(tourName, out var tourId))
                continue;

            foreach (var (serviceName, isIncluded, sortOrder, isOptional) in links)
            {
                if (!services.TryGetValue(serviceName, out var serviceId))
                    continue;

                var existing = await db.Set<TourService>()
                    .FirstOrDefaultAsync(x => x.TourId == tourId && x.ServiceId == serviceId, ct);
                if (existing is null)
                {
                    db.Set<TourService>()
                        .Add(new TourService(tourId, serviceId, isIncluded, sortOrder, isOptional));
                }
            }
        }

        await db.SaveChangesAsync(ct);
    }
}
