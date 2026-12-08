using System.Security.Cryptography;
using System.Text;
using Auth.Domain.Entities;
using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Correspondence.Domain.Entities;
using Correspondence.Domain.Enums;
using I18n.Domain.Entities;
using Messaging.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Entities;
using Operations.Domain.Entities;
using Operations.Domain.Enums;
using Passengers.Domain.Entities;
using People.Domain.Entities;
using People.Domain.Enums;
using Pricing.Domain.Entities;
using Sales.Domain.Entities;
using Setup.Application.Seeders;
using Suppliers.Domain.Entities;

namespace TourismHub.Infrastructure.Seeders;

/// <summary>
/// Movimiento comercial de muestra para desarrollo: 12 clientes de varias
/// nacionalidades, 2 asesores, 12 reservas (cotizadas, confirmadas y anuladas)
/// con líneas, pasajeros, pagos aprobados/en verificación, 2 incidentes,
/// buzón con hilos de correo y notificaciones. Dev-only e idempotente.
/// </summary>
public sealed class DevSampleBookingsSeeder(
    DbContext db,
    IHostEnvironment env,
    ILogger<DevSampleBookingsSeeder> logger
) : IStartupSeeder
{
    public string Name => "Dev.SampleBookingsSeed";
    public int Order => 93;

    public string ComputeHash() =>
        Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes("v5:bookings-seed-family-solo"))
        );

    public async Task SeedAsync(CancellationToken ct)
    {
        if (!env.IsDevelopment())
        {
            logger.LogDebug("Seeder {Name} omitido: no es ambiente Development.", Name);
            return;
        }

        var es = await db.Set<Language>().FirstOrDefaultAsync(x => x.Code == "es", ct);
        var en = await db.Set<Language>().FirstOrDefaultAsync(x => x.Code == "en", ct);
        var usd = await db.Set<Currency>().FirstOrDefaultAsync(c => c.Code == "USD", ct);
        var pen = await db.Set<Currency>().FirstOrDefaultAsync(c => c.Code == "PEN", ct);
        if (es is null || en is null || usd is null || pen is null)
        {
            logger.LogWarning("Seeder {Name} omitido: faltan idiomas o monedas base.", Name);
            return;
        }

        var customers = await SeedCustomersAsync(es.Id, en.Id, ct);
        var sellers = await SeedSellersAsync(ct);
        var tours = await LoadTourMapAsync(ct);
        await SeedBookingsAsync(customers, sellers, tours, es.Id, en.Id, ct);
        await SeedHeroBookingsAsync(customers, sellers, tours, es.Id, en.Id, ct);
        await EnsureBookingPackagesAsync(ct);
        await SeedIncidentsAsync(ct);
        await SeedMailboxAsync(ct);
        await SeedNotificationsAsync(ct);

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seeder {Name} completado.", Name);
    }

    // ------------------------------------------------------------------ personas y clientes

    private readonly record struct CustomerSeed(
        string FirstName,
        string LastName,
        IdDocumentType DocType,
        string DocNumber,
        string Language,
        string? Phone,
        string? Email
    );

    private async Task<Dictionary<string, Guid>> SeedCustomersAsync(
        Guid esId,
        Guid enId,
        CancellationToken ct
    )
    {
        var wanted = new CustomerSeed[]
        {
            new(
                "Laura",
                "Bennett",
                IdDocumentType.Passport,
                "US9876543",
                "en",
                "+15125550101",
                "laura.bennett@example.com"
            ),
            new(
                "Thomas",
                "Whitfield",
                IdDocumentType.Passport,
                "GB1122334",
                "en",
                "+442071234567",
                "t.whitfield@example.com"
            ),
            new(
                "Sophie",
                "Marchand",
                IdDocumentType.Passport,
                "FR4455667",
                "en",
                "+33612345678",
                null
            ),
            new(
                "Lukas",
                "Weber",
                IdDocumentType.Passport,
                "DE7788990",
                "en",
                null,
                "lukas.weber@example.com"
            ),
            new(
                "Mariana",
                "Torres",
                IdDocumentType.Dni,
                "70334455",
                "es",
                "+51944556677",
                "mariana.torres@example.com"
            ),
            new("Diego", "Quispe", IdDocumentType.Dni, "70445566", "es", "+51955667788", null),
            new(
                "Valeria",
                "Rojas",
                IdDocumentType.Dni,
                "70556677",
                "es",
                null,
                "vale.rojas@example.com"
            ),
            new(
                "Camila",
                "Fernández",
                IdDocumentType.Passport,
                "CL9988776",
                "es",
                "+56912345678",
                "camila.f@example.com"
            ),
            new(
                "João",
                "Silva",
                IdDocumentType.Passport,
                "BR5566778",
                "en",
                "+5511987654321",
                null
            ),
            new(
                "Emma",
                "Johnson",
                IdDocumentType.Passport,
                "US4433221",
                "en",
                "+14155550102",
                "emma.j@example.com"
            ),
            new("Rosa", "Huillca", IdDocumentType.Dni, "70667788", "es", "+51966778899", null),
            new(
                "Pierre",
                "Dubois",
                IdDocumentType.Passport,
                "FR2233445",
                "en",
                null,
                "p.dubois@example.com"
            ),
            new(
                "Carlos",
                "Mendoza",
                IdDocumentType.Dni,
                "45112233",
                "es",
                "+51987654321",
                "carlos.mendoza@example.com"
            ),
            new(
                "John",
                "Miller",
                IdDocumentType.Passport,
                "US7788991",
                "en",
                "+15125550199",
                "john.miller.solo@example.com"
            ),
        };

        var result = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in wanted)
        {
            var person =
                await db.Set<NaturalPerson>()
                    .FirstOrDefaultAsync(
                        x => x.FirstName == c.FirstName && x.DocumentNumber == c.DocNumber,
                        ct
                    ) as Person;
            if (person is null)
            {
                person = new NaturalPerson(c.FirstName, c.DocType, c.DocNumber, c.LastName);
                db.Set<Person>().Add(person);
                await db.SaveChangesAsync(ct);
                if (c.Phone is not null)
                    person.AddPhone(c.Phone, PhoneType.Mobile, true);
                if (c.Email is not null)
                    person.AddEmail(c.Email, ContactEmailType.Personal, true);
                await db.SaveChangesAsync(ct);
            }

            var customer = await db.Set<Customer>()
                .FirstOrDefaultAsync(x => x.PersonId == person.Id, ct);
            if (customer is null)
            {
                customer = new Customer(person.Id, c.Language == "en" ? enId : esId);
                db.Set<Customer>().Add(customer);
                await db.SaveChangesAsync(ct);
            }

            result[$"{c.FirstName} {c.LastName}"] = customer.Id;
        }

        return result;
    }

    private async Task<List<Guid>> SeedSellersAsync(CancellationToken ct)
    {
        var wanted = new (string First, string Last, string Doc)[]
        {
            ("Luis", "Paredes", "40112233"),
            ("Camila", "Torres", "40223344"),
        };

        var ids = new List<Guid>();
        foreach (var (first, last, doc) in wanted)
        {
            var existing = await db.Set<NaturalPerson>()
                .FirstOrDefaultAsync(x => x.FirstName == first && x.DocumentNumber == doc, ct);
            Person person = existing ?? new NaturalPerson(first, IdDocumentType.Dni, doc, last);
            if (existing is null)
            {
                db.Set<Person>().Add(person);
                await db.SaveChangesAsync(ct);
            }

            var seller = await db.Set<Seller>()
                .FirstOrDefaultAsync(x => x.PersonId == person.Id, ct);
            if (seller is null)
            {
                seller = new Seller(person.Id);
                db.Set<Seller>().Add(seller);
                await db.SaveChangesAsync(ct);
            }

            ids.Add(seller.Id);
        }

        return ids;
    }

    private async Task<Dictionary<string, Guid>> LoadTourMapAsync(CancellationToken ct)
    {
        var names = new[]
        {
            "Camino Inca Clásico 4D/3N — Grupo Compartido",
            "Camino Inca Corto 2D/1N — Grupo Compartido",
            "Salkantay 5D/4N — Trek Alternativo",
            "Valle Sagrado + Machu Picchu 2D/1N",
            "Choquequirao 4D/3N — La Cuna de Oro",
            "City Tour Cusco Medio Día",
            "Laguna Humantay Full Day",
            "Montaña de 7 Colores Full Day",
            "Machu Picchu Full Day en Tren",
        };

        var map = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in names)
        {
            var row = await db.Set<EntityTranslation>()
                .FirstOrDefaultAsync(
                    t =>
                        t.EntityType == CatalogEntityTypes.Tour
                        && t.Field == "name"
                        && t.Locale == "es"
                        && t.Value == name,
                    ct
                );
            if (row is not null)
                map[name] = row.EntityId;
        }

        return map;
    }

    // ------------------------------------------------------------------ reservas

    private readonly record struct BookingSeed(
        string Code,
        string Customer,
        int SellerIdx,
        string Lang,
        string Currency,
        int Pax,
        DateOnly TravelDate,
        string Status,
        string Tour,
        decimal UnitPrice,
        string VariantLabel
    );

    private async Task SeedBookingsAsync(
        Dictionary<string, Guid> customers,
        List<Guid> sellers,
        Dictionary<string, Guid> tours,
        Guid esId,
        Guid enId,
        CancellationToken ct
    )
    {
        var wanted = new BookingSeed[]
        {
            new(
                "BK-2026-W001",
                "Laura Bennett",
                0,
                "en",
                "USD",
                2,
                new DateOnly(2026, 9, 15),
                "CONFIRMED",
                "Camino Inca Clásico 4D/3N — Grupo Compartido",
                780m,
                "Compartido · Adulto"
            ),
            new(
                "BK-2026-W002",
                "Thomas Whitfield",
                0,
                "en",
                "USD",
                4,
                new DateOnly(2026, 10, 12),
                "CONFIRMED",
                "Salkantay 5D/4N — Trek Alternativo",
                585m,
                "Compartido · Adulto"
            ),
            new(
                "BK-2026-W003",
                "Mariana Torres",
                1,
                "es",
                "PEN",
                2,
                new DateOnly(2026, 9, 28),
                "CONFIRMED",
                "Laguna Humantay Full Day",
                170m,
                "Compartido · Adulto"
            ),
            new(
                "BK-2026-W004",
                "Sophie Marchand",
                0,
                "en",
                "USD",
                2,
                new DateOnly(2026, 11, 9),
                "QUOTE",
                "Valle Sagrado + Machu Picchu 2D/1N",
                430m,
                "Compartido · Adulto"
            ),
            new(
                "BK-2026-W005",
                "Diego Quispe",
                1,
                "es",
                "PEN",
                5,
                new DateOnly(2026, 10, 5),
                "CONFIRMED",
                "City Tour Cusco Medio Día",
                110m,
                "Compartido · Adulto"
            ),
            new(
                "BK-2026-W006",
                "Lukas Weber",
                0,
                "en",
                "USD",
                1,
                new DateOnly(2026, 11, 20),
                "CONFIRMED",
                "Machu Picchu Full Day en Tren",
                295m,
                "Compartido · Adulto"
            ),
            new(
                "BK-2026-W007",
                "Valeria Rojas",
                1,
                "es",
                "PEN",
                3,
                new DateOnly(2026, 12, 14),
                "QUOTE",
                "Montaña de 7 Colores Full Day",
                135m,
                "Compartido · Extranjero"
            ),
            new(
                "BK-2026-W008",
                "Emma Johnson",
                0,
                "en",
                "USD",
                6,
                new DateOnly(2026, 10, 26),
                "CONFIRMED",
                "Camino Inca Clásico 4D/3N — Grupo Compartido",
                390m,
                "Compartido · Adulto"
            ),
            new(
                "BK-2026-W009",
                "João Silva",
                0,
                "en",
                "USD",
                2,
                new DateOnly(2026, 8, 18),
                "CANCELLED",
                "Salkantay 5D/4N — Trek Alternativo",
                640m,
                "Compartido · Adulto"
            ),
            new(
                "BK-2026-W010",
                "Camila Fernández",
                1,
                "es",
                "USD",
                2,
                new DateOnly(2026, 12, 27),
                "CONFIRMED",
                "Valle Sagrado + Machu Picchu 2D/1N",
                430m,
                "Compartido · Adulto"
            ),
            new(
                "BK-2026-W011",
                "Rosa Huillca",
                1,
                "es",
                "PEN",
                8,
                new DateOnly(2026, 10, 12),
                "QUOTE",
                "City Tour Cusco Medio Día",
                232m,
                "Compartido · Adulto"
            ),
            new(
                "BK-2026-W012",
                "Pierre Dubois",
                0,
                "en",
                "USD",
                2,
                new DateOnly(2027, 1, 19),
                "QUOTE",
                "Machu Picchu Full Day en Tren",
                295m,
                "Compartido · Adulto"
            ),
        };

        foreach (var b in wanted)
        {
            if (!customers.TryGetValue(b.Customer, out var customerId))
                continue;
            if (!tours.TryGetValue(b.Tour, out var tourId))
                continue;
            var existing = await db.Set<Booking>().FirstOrDefaultAsync(x => x.Code == b.Code, ct);
            if (existing is not null)
                continue;

            var tieredIds = await db.Set<VariantPriceTier>()
                .Select(t => t.TourVariantId)
                .ToListAsync(ct);
            var variant =
                await db.Set<TourVariant>()
                    .Where(v => v.TourId == tourId && tieredIds.Contains(v.Id))
                    .FirstOrDefaultAsync(ct)
                ?? await db.Set<TourVariant>().FirstOrDefaultAsync(v => v.TourId == tourId, ct);
            if (variant is null)
            {
                logger.LogWarning("Seeder {Name}: {Code} sin variantes, se omite.", Name, b.Code);
                continue;
            }

            var booking = new Booking(
                b.Code,
                customerId,
                sellers[b.SellerIdx % sellers.Count],
                b.Lang == "en" ? enId : esId,
                b.Currency,
                b.Pax,
                name: null,
                travelDate: b.TravelDate
            );
            db.Set<Booking>().Add(booking);
            await db.SaveChangesAsync(ct);

            var sort = 0;
            var lineTotal = b.UnitPrice * b.Pax;
            db.Set<BookingItem>()
                .Add(
                    BookingItem.ForVariant(
                        booking.Id,
                        tourId,
                        b.Tour,
                        variant.Id,
                        b.VariantLabel,
                        b.Pax,
                        LinePrice.Same(lineTotal, b.Currency),
                        sort++
                    )
                );

            await db.SaveChangesAsync(ct);
            booking.RecalculateTotal(lineTotal);
            if (b.Status == "CONFIRMED" || b.Status == "CANCELLED")
                booking.Confirm(hasTourLine: true);
            if (b.Status == "CANCELLED")
                booking.Cancel();
            await db.SaveChangesAsync(ct);

            await SeedPassengersAsync(booking.Id, b, ct);
            if (b.Status == "CONFIRMED")
                await SeedPaymentsAsync(booking.Id, lineTotal, b.Currency, ct);
        }
    }

    private async Task SeedPassengersAsync(Guid bookingId, BookingSeed b, CancellationToken ct)
    {
        var hasTourLines = await db.Set<BookingItem>()
            .AnyAsync(x => x.BookingId == bookingId && x.TourVariantId != null, ct);
        if (!hasTourLines)
            return;

        var firstNames = new (string Name, string? Nat, string? Doc, string? Birth)[]
        {
            ("Ana Quispe Mamani", "PE", "DNI 48123456", "1990-04-12"),
            ("Jorge Paredes León", "PE", "DNI 48234567", "1988-11-03"),
            ("Emily Carter", "US", "Passport US9988776", "1995-06-21"),
            ("Marco Rossi", "IT", "Passport IT1122334", null),
            ("Lucía Fernández", null, null, null),
            ("Pedro Huamán", "PE", null, null),
            ("Sarah Miller", "US", "Passport US6677889", "1992-01-30"),
            ("Carlos Vega", "PE", "DNI 48345678", "1985-09-14"),
        };

        var count = b.Pax;
        for (var k = 0; k < count; k++)
        {
            var src = firstNames[k % firstNames.Length];
            var passenger = new Passenger(bookingId, src.Name);
            db.Set<Passenger>().Add(passenger);
            if (src.Nat is not null)
                passenger.UpdateIdentity(
                    src.Name,
                    src.Nat,
                    src.Doc?.Split(' ')[0],
                    src.Doc?.Contains(' ') == true ? src.Doc.Split(' ', 2)[1] : null,
                    src.Birth is null ? null : DateOnly.Parse(src.Birth)
                );
            if (k == 0)
                passenger.UpdateLogistics(
                    "Hotel Casa Andina Plaza",
                    k % 2 == 0 ? "Vegetariano" : null,
                    null,
                    "Contacto " + src.Name.Split(' ')[0],
                    "+51900000001"
                );
        }

        await db.SaveChangesAsync(ct);
    }

    private async Task<Guid?> FindVariantIdAsync(
        Guid tourId,
        string[] valueCodes,
        CancellationToken ct
    )
    {
        var variants = await db.Set<TourVariant>().Where(v => v.TourId == tourId).ToListAsync(ct);

        foreach (var variant in variants)
        {
            var codes = await (
                from vv in db.Set<TourVariantValue>()
                where vv.TourVariantId == variant.Id
                join tav in db.Set<TourAttributeValue>() on vv.TourAttributeValueId equals tav.Id
                join vav in db.Set<VariantAttributeValue>()
                    on tav.VariantAttributeValueId equals vav.Id
                select vav.Code
            ).ToListAsync(ct);

            if (valueCodes.All(c => codes.Contains(c, StringComparer.OrdinalIgnoreCase)))
                return variant.Id;
        }

        return null;
    }

    private async Task SeedHeroBookingsAsync(
        Dictionary<string, Guid> customers,
        List<Guid> sellers,
        Dictionary<string, Guid> tours,
        Guid esId,
        Guid enId,
        CancellationToken ct
    )
    {
        // ----------------- Escenario A: Familia (5 PAX) -----------------
        if (
            customers.TryGetValue("Carlos Mendoza", out var famCustId)
            && tours.TryGetValue("Salkantay 5D/4N — Trek Alternativo", out var salkantayId)
        )
        {
            var famCode = "BK-2026-FAM01";
            var existing = await db.Set<Booking>().FirstOrDefaultAsync(x => x.Code == famCode, ct);

            if (existing is null)
            {
                var sellerId = sellers.Count > 0 ? sellers[0] : Guid.Empty;
                var famBooking = new Booking(
                    famCode,
                    famCustId,
                    sellerId,
                    esId,
                    "USD",
                    5,
                    name: "Expedición Familiar Salkantay (5 PAX)",
                    travelDate: new DateOnly(2026, 11, 18)
                );
                db.Set<Booking>().Add(famBooking);
                await db.SaveChangesAsync(ct);

                var adultVarId =
                    await FindVariantIdAsync(salkantayId, ["SHARED", "ADULT"], ct)
                    ?? (
                        await db.Set<TourVariant>()
                            .FirstOrDefaultAsync(v => v.TourId == salkantayId, ct)
                    )?.Id;
                var childVarId =
                    await FindVariantIdAsync(salkantayId, ["SHARED", "CHILD"], ct) ?? adultVarId;

                if (adultVarId is not null && childVarId is not null)
                {
                    var sort = 0;
                    var adultItem = BookingItem.ForVariant(
                        famBooking.Id,
                        salkantayId,
                        "Salkantay 5D/4N — Trek Alternativo",
                        adultVarId.Value,
                        "Compartido · Adulto",
                        2,
                        LinePrice.Same(585m * 2, "USD"),
                        sort++
                    );
                    db.Set<BookingItem>().Add(adultItem);

                    var childItem = BookingItem.ForVariant(
                        famBooking.Id,
                        salkantayId,
                        "Salkantay 5D/4N — Trek Alternativo",
                        childVarId.Value,
                        "Compartido · Niño",
                        3,
                        LinePrice.Same(525m * 3, "USD"),
                        sort++
                    );
                    db.Set<BookingItem>().Add(childItem);

                    var lineTotal = (585m * 2) + (525m * 3);

                    await db.SaveChangesAsync(ct);
                    famBooking.RecalculateTotal(lineTotal);
                    famBooking.Confirm(hasTourLine: true);
                    await db.SaveChangesAsync(ct);

                    // Pasajeros de la reserva familiar
                    var p1 = new Passenger(famBooking.Id, "Carlos Mendoza");
                    db.Set<Passenger>().Add(p1);
                    p1.UpdateIdentity(
                        "Carlos Mendoza",
                        "PE",
                        "DNI",
                        "45112233",
                        new DateOnly(1986, 4, 12)
                    );
                    p1.UpdateLogistics(
                        "Hotel Costa del Sol Ramada Cusco",
                        dietaryRestrictions: null,
                        medicalNotes: "Ninguna",
                        emergencyContactName: "Carlos Mendoza (Titular)",
                        emergencyContactPhone: "+51987654321"
                    );

                    var p2 = new Passenger(famBooking.Id, "Elena Vega de Mendoza");
                    db.Set<Passenger>().Add(p2);
                    p2.UpdateIdentity(
                        "Elena Vega de Mendoza",
                        "PE",
                        "DNI",
                        "46223344",
                        new DateOnly(1988, 9, 25)
                    );
                    p2.UpdateLogistics(
                        "Hotel Costa del Sol Ramada Cusco",
                        dietaryRestrictions: "Intolerancia severa a la lactosa (sin lácteos)",
                        medicalNotes: null,
                        emergencyContactName: "Carlos Mendoza (Esposo)",
                        emergencyContactPhone: "+51987654321"
                    );

                    // Pasajeros niños en Línea 2
                    var p3 = new Passenger(famBooking.Id, "Mateo Mendoza Vega");
                    db.Set<Passenger>().Add(p3);
                    p3.UpdateIdentity(
                        "Mateo Mendoza Vega",
                        "PE",
                        "DNI",
                        "75112233",
                        new DateOnly(2014, 5, 10)
                    );
                    p3.UpdateLogistics(
                        "Hotel Costa del Sol Ramada Cusco",
                        dietaryRestrictions: null,
                        medicalNotes: "Hijo mayor (12 años) · Tarifa infantil acreditada",
                        emergencyContactName: "Carlos Mendoza (Padre)",
                        emergencyContactPhone: "+51987654321"
                    );

                    var p4 = new Passenger(famBooking.Id, "Sofía Mendoza Vega");
                    db.Set<Passenger>().Add(p4);
                    p4.UpdateIdentity(
                        "Sofía Mendoza Vega",
                        "PE",
                        "DNI",
                        "78223344",
                        new DateOnly(2017, 8, 22)
                    );
                    p4.UpdateLogistics(
                        "Hotel Costa del Sol Ramada Cusco",
                        dietaryRestrictions: "Menú infantil andino adaptado (no picante)",
                        medicalNotes: "Hija (9 años)",
                        emergencyContactName: "Carlos Mendoza (Padre)",
                        emergencyContactPhone: "+51987654321"
                    );

                    var p5 = new Passenger(famBooking.Id, "Lucas Mendoza Vega");
                    db.Set<Passenger>().Add(p5);
                    p5.UpdateIdentity(
                        "Lucas Mendoza Vega",
                        "PE",
                        "DNI",
                        "81334455",
                        new DateOnly(2020, 2, 14)
                    );
                    p5.UpdateLogistics(
                        "Hotel Costa del Sol Ramada Cusco",
                        dietaryRestrictions: "Menú infantil blando",
                        medicalNotes: "Hijo menor (6 años) · ALERGIA A FRUTOS SECOS (nueces/maní) · Epinefrina en botiquín familiar",
                        emergencyContactName: "Elena Vega (Madre)",
                        emergencyContactPhone: "+51987654321"
                    );

                    await db.SaveChangesAsync(ct);
                    await SeedPaymentsAsync(famBooking.Id, lineTotal, "USD", ct);
                }
            }
        }

        // ----------------- Escenario B: Viajero Solo (1 PAX) -----------------
        if (
            customers.TryGetValue("John Miller", out var soloCustId)
            && tours.TryGetValue("Choquequirao 4D/3N — La Cuna de Oro", out var choquequiraoId)
        )
        {
            var soloCode = "BK-2026-SOLO1";
            var existing = await db.Set<Booking>().FirstOrDefaultAsync(x => x.Code == soloCode, ct);

            if (existing is null)
            {
                var sellerId = sellers.Count > 1 ? sellers[1] : sellers.FirstOrDefault();
                var soloBooking = new Booking(
                    soloCode,
                    soloCustId,
                    sellerId,
                    enId,
                    "USD",
                    1,
                    name: "Expedición Choquequirao Solo Traveler",
                    travelDate: new DateOnly(2026, 12, 5)
                );
                db.Set<Booking>().Add(soloBooking);
                await db.SaveChangesAsync(ct);

                var soloVarId =
                    await FindVariantIdAsync(choquequiraoId, ["SHARED", "ADULT"], ct)
                    ?? (
                        await db.Set<TourVariant>()
                            .FirstOrDefaultAsync(v => v.TourId == choquequiraoId, ct)
                    )?.Id;

                if (soloVarId is not null)
                {
                    var sort = 0;
                    var soloItem = BookingItem.ForVariant(
                        soloBooking.Id,
                        choquequiraoId,
                        "Choquequirao 4D/3N — La Cuna de Oro",
                        soloVarId.Value,
                        "Compartido · Adulto",
                        1,
                        LinePrice.Same(550m, "USD"),
                        sort++
                    );
                    db.Set<BookingItem>().Add(soloItem);

                    var lineTotal = 550m;

                    await db.SaveChangesAsync(ct);
                    soloBooking.RecalculateTotal(lineTotal);
                    soloBooking.Confirm(hasTourLine: true);
                    await db.SaveChangesAsync(ct);

                    var soloPassenger = new Passenger(soloBooking.Id, "John Miller");
                    db.Set<Passenger>().Add(soloPassenger);
                    soloPassenger.UpdateIdentity(
                        "John Miller",
                        "US",
                        "Passport",
                        "US7788991",
                        new DateOnly(1994, 11, 15)
                    );
                    soloPassenger.UpdateLogistics(
                        "Hostal Pariwana Cusco (Calle Mesón de la Estrella 136)",
                        dietaryRestrictions: "Strict vegetarian / vegan friendly (no meat, no fish, no poultry)",
                        medicalNotes: "Solo trekker · Excellent physical condition",
                        emergencyContactName: "Mary Miller (Sister - US)",
                        emergencyContactPhone: "+15125550188"
                    );

                    await db.SaveChangesAsync(ct);
                    await SeedPaymentsAsync(soloBooking.Id, lineTotal, "USD", ct);
                }
            }
        }
    }

    private async Task SeedPaymentsAsync(
        Guid bookingId,
        decimal total,
        string currency,
        CancellationToken ct
    )
    {
        var holder = await db.Set<PaymentHolder>()
            .FirstOrDefaultAsync(h => h.BookingId == bookingId, ct);
        if (holder is null)
        {
            var booking = await db.Set<Booking>().FirstOrDefaultAsync(b => b.Id == bookingId, ct);
            var holderName = "Cliente Principal";
            if (booking is not null)
            {
                var cust = await db.Set<Customer>()
                    .FirstOrDefaultAsync(c => c.Id == booking.CustomerId, ct);
                if (cust is not null)
                {
                    var p = await db.Set<Person>()
                        .FirstOrDefaultAsync(x => x.Id == cust.PersonId, ct);
                    if (p is not null)
                    {
                        holderName = p.DisplayName;
                    }
                }
            }
            holder = new PaymentHolder(bookingId, holderName, total);
            db.Set<PaymentHolder>().Add(holder);
            await db.SaveChangesAsync(ct);
        }

        if (await db.Set<Payment>().AnyAsync(p => p.PaymentHolderId == holder.Id, ct))
            return;

        var rate = currency == "USD" ? 1m : 3.78m;
        var when = DateTimeOffset.UtcNow.AddDays(-20);

        // 60% en efectivo aprobado + 40% por transferencia con comprobante.
        var cash = Payment.Register(
            holder.Id,
            Math.Round(total * 0.6m, 2),
            currency,
            rate,
            when,
            PaymentMethod.Cash,
            reference: "OP-CAJA-" + holder.Id.ToString("N")[..6].ToUpperInvariant()
        );
        db.Set<Payment>().Add(cash);
        cash.Approve();

        var transfer = Payment.Register(
            holder.Id,
            Math.Round(total * 0.4m, 2),
            currency,
            rate,
            when.AddDays(2),
            PaymentMethod.Transfer,
            reference: "TRF-2026-" + holder.Id.ToString("N")[..6].ToUpperInvariant()
        );
        db.Set<Payment>().Add(transfer);
        transfer.AttachReceipt(
            new Storage.Domain.ValueObjects.StoredFile(
                "https://files.dev.local/vouchers/" + transfer.Id.ToString("N") + ".pdf",
                "voucher.pdf",
                "application/pdf"
            )
        );
        transfer.Approve();

        await db.SaveChangesAsync(ct);
    }

    // ------------------------------------------------------------------ paquete e itinerario

    /// <summary>
    /// Días del paquete copiados del tour + costos operativos por día. Al confirmar,
    /// el handler genera los servicios de compra; para las ya confirmadas sin
    /// servicios se crean directo (mismo mapeo que el handler).
    /// </summary>
    private async Task EnsureBookingPackagesAsync(CancellationToken ct)
    {
        var bookings = await db.Set<Booking>().ToListAsync(ct);
        foreach (var booking in bookings)
        {
            var firstItem = await db.Set<BookingItem>()
                .Where(x => x.BookingId == booking.Id)
                .OrderBy(x => x.SortOrder)
                .FirstOrDefaultAsync(ct);
            if (firstItem is null)
                continue;

            var tourDays = await db.Set<Catalog.Domain.Entities.Itinerary>()
                .Where(x => x.TourId == firstItem.TourId)
                .OrderBy(x => x.DayNumber)
                .ToListAsync(ct);
            if (tourDays.Count == 0)
                continue;

            var titles = await db.Set<EntityTranslation>()
                .Where(t =>
                    t.EntityType == Catalog.Domain.I18n.CatalogEntityTypes.Itinerary
                    && (t.Field == "title" || t.Field == "description")
                    && t.Locale == "es"
                    && tourDays.Select(d => d.Id).Contains(t.EntityId)
                )
                .ToListAsync(ct);
            string Text(Guid id, string field) =>
                titles.FirstOrDefault(t => t.EntityId == id && t.Field == field)?.Value
                ?? $"Día {tourDays.First(d => d.Id == id).DayNumber}";

            foreach (var leg in tourDays)
            {
                var day = await db.Set<BookingItinerary>()
                    .FirstOrDefaultAsync(
                        x => x.BookingId == booking.Id && x.DayNumber == leg.DayNumber,
                        ct
                    );
                if (day is null)
                {
                    day = new BookingItinerary(
                        booking.Id,
                        firstItem.Id,
                        leg.DayNumber,
                        Text(leg.Id, "title"),
                        Text(leg.Id, "description"),
                        leg.Id
                    );
                    db.Set<BookingItinerary>().Add(day);
                    await db.SaveChangesAsync(ct);
                }
                else if (!day.IsEdited)
                {
                    day.Update(Text(leg.Id, "title"), Text(leg.Id, "description"));
                    await db.SaveChangesAsync(ct);
                }

                var templateCosts = await db.Set<Suppliers.Domain.Entities.ItineraryCost>()
                    .Where(x => x.ItineraryId == leg.Id)
                    .ToListAsync(ct);
                foreach (var template in templateCosts)
                {
                    var exists = await db.Set<BookingItineraryCost>()
                        .AnyAsync(
                            x =>
                                x.BookingItineraryId == day.Id
                                && x.ServiceId == template.ServiceId
                                && x.SupplierId == template.SupplierId,
                            ct
                        );
                    if (!exists)
                        db.Set<BookingItineraryCost>()
                            .Add(
                                new BookingItineraryCost(
                                    day.Id,
                                    template.ServiceId,
                                    template.SupplierId,
                                    template.BillingUnit,
                                    template.Quantity,
                                    template.UnitPrice,
                                    template.CurrencyId
                                )
                            );
                }
            }

            await db.SaveChangesAsync(ct);
        }
    }

    // ------------------------------------------------------------------ incidentes

    private async Task SeedIncidentsAsync(CancellationToken ct)
    {
        var open = await db.Set<Booking>().FirstOrDefaultAsync(x => x.Code == "BK-2026-W002", ct);
        var closed = await db.Set<Booking>().FirstOrDefaultAsync(x => x.Code == "BK-2026-W008", ct);

        if (open is not null && !await db.Set<Incident>().AnyAsync(x => x.BookingId == open.Id, ct))
        {
            var incident = new Incident(
                open.Id,
                null,
                null,
                IncidentType.TransportDelay,
                "El bus de traslado llegó 45 minutos tarde al punto de encuentro en Mollepata.",
                120m,
                "PEN",
                "Cusco Vans EIRL"
            );
            db.Set<Incident>().Add(incident);
        }

        if (
            closed is not null
            && !await db.Set<Incident>().AnyAsync(x => x.BookingId == closed.Id, ct)
        )
        {
            var incident = new Incident(
                closed.Id,
                null,
                null,
                IncidentType.HotelComplaint,
                "Habitación con humedad en el segundo piso; se cambió a los pasajeros a otra habitación.",
                null,
                null,
                "Hotel Casa Andina Plaza"
            );
            db.Set<Incident>().Add(incident);
            incident.ChangeStatus(
                "RESOLVED",
                "Se reubicó a los pasajeros y se compensó el desayuno."
            );
        }

        await db.SaveChangesAsync(ct);
    }

    // ------------------------------------------------------------------ buzón y notificaciones

    private async Task SeedMailboxAsync(CancellationToken ct)
    {
        var admin = await db.Set<Account>()
            .FirstOrDefaultAsync(a => a.Email == "admin@tourism-hub.dev" && a.IsActive, ct);
        if (admin is null)
        {
            logger.LogWarning("Seeder {Name}: sin cuenta admin, se omite el buzón.", Name);
            return;
        }

        var mailbox = await db.Set<MailboxAccount>()
            .FirstOrDefaultAsync(x => x.AccountId == admin.Id, ct);
        if (mailbox is null)
        {
            mailbox = MailboxAccount.Connect(admin.Id, "reservas@proveedor-ejemplo.com", "DEV-NO-REAL");
            db.Set<MailboxAccount>().Add(mailbox);
            await db.SaveChangesAsync(ct);
        }

        if (!await db.Set<EmailThread>().AnyAsync(x => x.MailboxAccountId == mailbox.Id, ct))
        {
            var t1 = EmailThread.Start(
                mailbox.Id,
                "laura.bennett@example.com",
                "Consulta grupo septiembre",
                null
            );
            db.Set<EmailThread>().Add(t1);
            await db.SaveChangesAsync(ct);
            var inbound1 = EmailMessage.CreateInbound(
                t1.Id,
                mailbox.Id,
                "gmail-msg-001",
                null,
                null,
                "laura.bennett@example.com",
                "reservas@proveedor-ejemplo.com",
                "Consulta grupo septiembre",
                "Hola, somos 2 adultos y queremos el Camino Inca clásico en septiembre. ¿Tienen espacio?",
                null,
                DateTimeOffset.UtcNow.AddDays(-9)
            );
            db.Set<EmailMessage>().Add(inbound1);
            t1.RegisterInbound("Consulta grupo septiembre", DateTimeOffset.UtcNow.AddDays(-9));
            var (irt, refs) = EmailMessage.BuildReplyHeaders(inbound1);
            db.Set<EmailMessage>()
                .Add(
                    EmailMessage.CreateOutbound(
                        t1.Id,
                        mailbox.Id,
                        "reservas@proveedor-ejemplo.com",
                        "laura.bennett@example.com",
                        "Re: Consulta grupo septiembre",
                        "Hola Laura, sí tenemos espacio el 15 de septiembre. Te envío la cotización.",
                        null,
                        irt,
                        refs
                    )
                );
            t1.RegisterOutbound(DateTimeOffset.UtcNow.AddDays(-8));

            var t2 = EmailThread.Start(
                mailbox.Id,
                "t.whitfield@example.com",
                "Salkantay availability October",
                null
            );
            db.Set<EmailThread>().Add(t2);
            await db.SaveChangesAsync(ct);
            db.Set<EmailMessage>()
                .Add(
                    EmailMessage.CreateInbound(
                        t2.Id,
                        mailbox.Id,
                        "gmail-msg-002",
                        null,
                        null,
                        "t.whitfield@example.com",
                        "reservas@proveedor-ejemplo.com",
                        "Salkantay availability October",
                        "Hi, party of 4 looking at Salkantay 5D/4N departing Oct 12. Is it confirmed?",
                        null,
                        DateTimeOffset.UtcNow.AddDays(-4)
                    )
                );
            t2.RegisterInbound("Salkantay availability October", DateTimeOffset.UtcNow.AddDays(-4));

            var t3 = EmailThread.Start(
                mailbox.Id,
                "ventas@tren-ejemplo.com",
                "Bloqueo de espacios tren octubre",
                null,
                EmailCategory.Updates
            );
            db.Set<EmailThread>().Add(t3);
            await db.SaveChangesAsync(ct);
            db.Set<EmailMessage>()
                .Add(
                    EmailMessage.CreateOutbound(
                        t3.Id,
                        mailbox.Id,
                        "reservas@proveedor-ejemplo.com",
                        "ventas@tren-ejemplo.com",
                        "Bloqueo de espacios tren octubre",
                        "Estimados, solicitamos bloquear 10 espacios en el Expedition del 12 de octubre.",
                        null,
                        null,
                        null
                    )
                );
            t3.RegisterOutbound(DateTimeOffset.UtcNow.AddDays(-6));
            db.Set<EmailMessage>()
                .Add(
                    EmailMessage.CreateInbound(
                        t3.Id,
                        mailbox.Id,
                        "gmail-msg-003",
                        null,
                        null,
                        "ventas@tren-ejemplo.com",
                        "reservas@proveedor-ejemplo.com",
                        "Re: Bloqueo de espacios tren octubre",
                        "Confirmado el bloqueo por 10 espacios. Adjuntamos la constancia.",
                        null,
                        DateTimeOffset.UtcNow.AddDays(-5)
                    )
                );
            t3.RegisterInbound(
                "Re: Bloqueo de espacios tren octubre",
                DateTimeOffset.UtcNow.AddDays(-5)
            );
            t3.MarkRead();

            var inboundWithFile = await db.Set<EmailMessage>()
                .FirstOrDefaultAsync(
                    x => x.ThreadId == t3.Id && x.Direction == EmailDirection.Inbound,
                    ct
                );
            if (inboundWithFile is not null)
                db.Set<EmailAttachment>()
                    .Add(
                        EmailAttachment.Create(
                            inboundWithFile.Id,
                            "constancia-bloqueo.pdf",
                            "application/pdf",
                            184320,
                            "https://files.dev.local/mail/constancia-bloqueo.pdf"
                        )
                    );

            await db.SaveChangesAsync(ct);
        }

        mailbox.Disconnect();
        await db.SaveChangesAsync(ct);
    }

    private async Task SeedNotificationsAsync(CancellationToken ct)
    {
        var admin = await db.Set<Account>()
            .FirstOrDefaultAsync(a => a.Email == "admin@tourism-hub.dev" && a.IsActive, ct);
        if (admin is null)
            return;

        if (await db.Set<Notification>().AnyAsync(x => x.AccountId == admin.Id, ct))
            return;

        var now = DateTimeOffset.UtcNow;
        var items = new Notification[]
        {
            new(
                admin.Id,
                new SimpleContent("La reserva BK-2026-W001 fue confirmada."),
                "Success",
                type: NotificationType.General,
                priority: NotificationPriority.Normal,
                category: "Reservations",
                title: "Reserva confirmada",
                expiresAt: now.AddDays(30)
            ),
            new(
                admin.Id,
                new SimpleContent(
                    "Se aprobó un pago por transferencia de la reserva BK-2026-W002."
                ),
                "Success",
                type: NotificationType.General,
                priority: NotificationPriority.Normal,
                category: "Finance",
                title: "Pago aprobado"
            ),
            new(
                admin.Id,
                new SimpleContent(
                    "La salida del Salkantay del 15 de septiembre tiene 10 de 12 cupos ocupados."
                ),
                "Warning",
                type: NotificationType.General,
                priority: NotificationPriority.High,
                category: "Operations",
                title: "Salida casi llena"
            ),
            new(
                admin.Id,
                new SimpleContent(
                    "Incidente abierto: retraso de transporte en la reserva BK-2026-W002."
                ),
                "Error",
                type: NotificationType.Mention,
                priority: NotificationPriority.Urgent,
                category: "Operations",
                title: "Incidente abierto"
            ),
            new(
                admin.Id,
                new SimpleContent("3 nuevas cotizaciones pendientes de seguimiento."),
                "Info",
                type: NotificationType.General,
                priority: NotificationPriority.Normal,
                category: "Reservations",
                title: "Cotizaciones pendientes"
            ),
            new(
                admin.Id,
                new SimpleContent("El tipo de cambio USD/PEN de hoy ya está cargado."),
                "Info",
                type: NotificationType.General,
                priority: NotificationPriority.Normal,
                category: "Finance",
                title: "Tipo de cambio"
            ),
        };

        foreach (var n in items)
            db.Set<Notification>().Add(n);
        items[4].MarkAsRead();
        items[5].MarkAsRead();

        await db.SaveChangesAsync(ct);
    }
}
