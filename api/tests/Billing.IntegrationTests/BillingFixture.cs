using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using People.Domain.Entities;
using People.Domain.Enums;
using Sales.Domain.Entities;
using Testcontainers.PostgreSql;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace Billing.IntegrationTests;

/// <summary>
/// Postgres real y efímero. Cobranzas se prueba acá y no sólo con dobles porque lo que puede
/// fallar es justamente lo que un fake no reproduce: la traducción a SQL del neto con
/// devoluciones, y que el evento de dominio que abre la cuenta por cobrar corra dentro de la
/// misma transacción.
/// </summary>
public sealed class BillingFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(
        "postgres:16-alpine"
    ).Build();

    public string ConnectionString => _container.GetConnectionString();

    public ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;

        return new ApplicationDbContext(options);
    }

    /// <summary>
    /// Deja una reserva lista para cobrarle, con su cadena de FKs. Devuelve el id de la reserva.
    /// El total se fija con <c>RecalculateTotal</c>, igual que al agregar una línea.
    /// </summary>
    private Guid? _languageId;
    private readonly SemaphoreSlim _languageLock = new(1, 1);

    /// <summary>
    /// Contador en vez de <c>Random</c>: el código de reserva y el documento tienen único, y con
    /// suficientes tests dos valores al azar terminan chocando.
    /// </summary>
    private int _sequence;

    private int NextSequence() => Interlocked.Increment(ref _sequence);

    /// <summary>
    /// Un solo idioma para toda la colección: el código es ISO 639-1 y tiene único, así que no se
    /// puede inventar uno por reserva.
    /// </summary>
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
    /// Deja una reserva lista para cobrarle, con su cadena de FKs. Devuelve el id de la reserva.
    /// El total se fija con <c>RecalculateTotal</c>, igual que al agregar una línea.
    /// </summary>
    public async Task<Guid> SeedBookingAsync(decimal totalAmount, string currency = "USD")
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
            currency,
            2,
            travelDate: DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30))
        );
        db.Set<Booking>().Add(booking);
        await db.SaveChangesAsync();

        if (totalAmount > 0)
        {
            booking.RecalculateTotal(totalAmount);
            await db.SaveChangesAsync();
        }

        return booking.Id;
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync() => await _container.DisposeAsync();
}

[CollectionDefinition(nameof(BillingCollection))]
public sealed class BillingCollection : ICollectionFixture<BillingFixture>;
