using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using People.Domain.Entities;
using People.Domain.Enums;
using Pricing.Domain.Entities;
using Sales.Domain.Entities;
using Testcontainers.PostgreSql;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace Passengers.IntegrationTests;

/// <summary>
/// Postgres real y efímero. El roster se prueba acá y no sólo con dobles porque lo que puede
/// fallar es justamente lo que un fake no reproduce: que la subconsulta correlacionada que cuenta
/// pasajeros por línea baje a SQL, y que los dos CHECK de la tabla rechacen lo que deben.
/// </summary>
public sealed class PassengersFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(
        "postgres:16-alpine"
    ).Build();

    private Guid? _languageId;
    private readonly SemaphoreSlim _languageLock = new(1, 1);
    private int _sequence;

    public string ConnectionString => _container.GetConnectionString();

    public ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;

        return new ApplicationDbContext(options);
    }

    /// <summary>Contador y no <c>Random</c>: el código de reserva y el documento tienen único.</summary>
    private int NextSequence() => Interlocked.Increment(ref _sequence);

    private async Task<Guid> GetLanguageIdAsync()
    {
        if (_languageId is not null)
            return _languageId.Value;

        await _languageLock.WaitAsync();
        try
        {
            if (_languageId is null)
            {
                await using var db = CreateContext();
                var language = new Language("es", "Español");
                db.Set<Language>().Add(language);
                await db.SaveChangesAsync();
                _languageId = language.Id;
            }
        }
        finally
        {
            _languageLock.Release();
        }

        return _languageId.Value;
    }

    /// <summary>
    /// Una reserva con sus líneas: tantas de tour como cupos se pidan, más una de extra para
    /// comprobar que el roster la ignora y que no admite pasajeros.
    /// </summary>
    public async Task<SeededBooking> SeedBookingWithLinesAsync(params int[] seatsPerTourLine)
    {
        var languageId = await GetLanguageIdAsync();
        await using var db = CreateContext();

        var seq = NextSequence();
        var tour = new Tour(days: 2, nights: 1);
        var customerPerson = new NaturalPerson(
            "Cliente",
            IdDocumentType.Dni,
            $"1{seq:D7}",
            "De Prueba"
        );
        var sellerPerson = new NaturalPerson(
            "Asesor",
            IdDocumentType.Dni,
            $"2{seq:D7}",
            "De Prueba"
        );

        db.Set<Tour>().Add(tour);
        db.Set<Person>().Add(customerPerson);
        db.Set<Person>().Add(sellerPerson);
        await db.SaveChangesAsync();

        var customer = new Customer(customerPerson.Id, languageId);
        var seller = new Seller(sellerPerson.Id);
        db.Set<Customer>().Add(customer);
        db.Set<Seller>().Add(seller);
        await db.SaveChangesAsync();

        var booking = new Booking(
            $"RES-{seq:D5}",
            customer.Id,
            seller.Id,
            languageId,
            "USD",
            2,
            travelDate: DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30))
        );
        db.Set<Booking>().Add(booking);
        await db.SaveChangesAsync();

        var tourLineIds = new List<Guid>();
        var total = 0m;

        for (var index = 0; index < seatsPerTourLine.Length; index++)
        {
            var quantity = seatsPerTourLine[index];
            var variant = new TourVariant(tour.Id, [Guid.NewGuid()]);
            db.Set<TourVariant>().Add(variant);
            await db.SaveChangesAsync();

            var line = BookingItem.ForVariant(
                booking.Id,
                tour.Id,
                "Tour de prueba",
                variant.Id,
                variantLabel: index == 0 ? "PRIVATE · ADULT" : $"PRIVATE · LINEA{index}",
                quantity,
                LinePrice.Same(100m, "USD"),
                sortOrder: index
            );
            db.Set<BookingItem>().Add(line);
            await db.SaveChangesAsync();

            tourLineIds.Add(line.Id);
            total += 100m * quantity;
        }

        booking.RecalculateTotal(total);
        await db.SaveChangesAsync();

        return new SeededBooking(booking.Id, tourLineIds);
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync() => await _container.DisposeAsync();
}

public sealed record SeededBooking(Guid BookingId, IReadOnlyList<Guid> TourLineIds);

[CollectionDefinition(nameof(PassengersCollection))]
public sealed class PassengersCollection : ICollectionFixture<PassengersFixture>;
