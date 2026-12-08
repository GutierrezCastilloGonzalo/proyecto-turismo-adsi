using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using I18n.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using People.Domain.Entities;
using People.Domain.Enums;
using Pricing.Domain.Entities;
using Purchases.Domain.Entities;
using Purchases.Domain.Enums;
using Sales.Domain.Entities;
using Suppliers.Domain.Entities;
using Testcontainers.PostgreSql;
using TourismHub.Infrastructure;
using TourismHub.Infrastructure.Persistence;

namespace Purchases.IntegrationTests;

/// <summary>
/// Postgres real y efímero. Compras se prueba acá porque lo que importa no lo reproduce un doble:
/// la FK Restrict contra los costos de la venta (23503), el índice único parcial de costo vivo, la
/// secuencia de códigos y el advisory lock, que sólo existen en la base.
///
/// <para>
/// Idiomas, monedas y la categoría de proveedor se crean una vez para toda la colección: tienen
/// únicos (código ISO, nombre) y no se pueden inventar por test. El resto se crea por test con un
/// contador, así ningún test ve los datos de otro.
/// </para>
/// </summary>
public sealed class PurchasesFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(
        "postgres:16-alpine"
    ).Build();

    private int _sequence;
    private ServiceProvider _services = null!;

    public string ConnectionString => _container.GetConnectionString();

    public Guid SpanishId { get; private set; }
    public Guid EnglishId { get; private set; }
    public Guid UsdId { get; private set; }
    public Guid PenId { get; private set; }
    public Guid SupplierCategoryId { get; private set; }

    public ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;

        return new ApplicationDbContext(options);
    }

    /// <summary>
    /// Scope del contenedor de PRODUCCIÓN (<c>AddInfrastructure</c> del host, igual que la API): el
    /// <c>ApplicationDbContext</c> que sale de acá trae los mismos interceptores, incluido el
    /// <c>DomainEventInterceptor</c> con MediatR, así que un evento pre-commit corre sus handlers
    /// reales dentro del guardado y en la misma transacción. <see cref="CreateContext"/> NO los
    /// trae (los tests de un solo módulo no los necesitan). Pedir los handlers por
    /// <c>ISender</c> del scope, como el controller.
    /// </summary>
    public AsyncServiceScope CreateScope() => _services.CreateAsyncScope();

    private int NextSequence() => Interlocked.Increment(ref _sequence);

    /// <summary>
    /// Concurrencia determinista. Abre otra transacción, aplica <paramref name="change"/> y lo
    /// guarda SIN confirmar (con <c>ApplicationDbContext.BeginTransactionAsync</c>, así un handler
    /// que corra dentro de <paramref name="change"/> ve la transacción y no la confirma); arranca
    /// <paramref name="command"/>, espera a verlo bloqueado y recién ahí confirma. Devuelve la tarea
    /// del comando para afirmar qué hizo con lo que encontró.
    /// </summary>
    public async Task<Task<T>> RunWhileAnotherTransactionHoldsAsync<T>(
        Func<ApplicationDbContext, Task> change,
        Func<Task<T>> command
    )
    {
        await using var holder = CreateContext();
        await holder.BeginTransactionAsync();
        await change(holder);
        await holder.SaveChangesAsync();

        var running = command();
        await WaitUntilABackendIsBlockedAsync();
        await holder.CommitTransactionAsync();
        return running;
    }

    /// <summary>
    /// Espera hasta que alguna conexión de la base esté bloqueada esperando un lock de fila
    /// (<c>pg_stat_activity.wait_event_type = 'Lock'</c>). Los tests de concurrencia lo usan para
    /// saber, sin <c>Task.Delay</c> a ciegas, que el comando ya llegó al lock antes de soltarlo.
    /// Los tests de la colección corren de a uno, así que la única espera posible es la del test.
    /// </summary>
    public async Task WaitUntilABackendIsBlockedAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            await using var command = new NpgsqlCommand(
                "SELECT count(*) FROM pg_stat_activity WHERE wait_event_type = 'Lock' AND datname = current_database()",
                connection
            );
            if ((long)(await command.ExecuteScalarAsync())! > 0)
                return;
            await Task.Delay(20);
        }

        throw new TimeoutException("Ninguna conexión quedó esperando un lock en 10 segundos.");
    }

    /// <summary>Reserva en cotización con cliente y asesor. Devuelve el id de la reserva.</summary>
    public async Task<Guid> SeedBookingAsync(DateOnly? travelDate = null, Guid? languageId = null)
    {
        var seq = NextSequence();
        await using var db = CreateContext();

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
        db.Set<Person>().Add(customerPerson);
        db.Set<Person>().Add(sellerPerson);
        await db.SaveChangesAsync();

        var customer = new Customer(customerPerson.Id, SpanishId);
        var seller = new Seller(sellerPerson.Id);
        db.Set<Customer>().Add(customer);
        db.Set<Seller>().Add(seller);
        await db.SaveChangesAsync();

        var booking = new Booking(
            $"RES-{seq:D5}",
            customer.Id,
            seller.Id,
            languageId ?? SpanishId,
            "USD",
            2,
            travelDate: travelDate
        );
        db.Set<Booking>().Add(booking);
        await db.SaveChangesAsync();

        return booking.Id;
    }

    /// <summary>Confirma una reserva sembrada; falla claramente si no tiene fecha de viaje.</summary>
    public async Task ConfirmBookingAsync(Guid bookingId)
    {
        await using var db = CreateContext();
        var booking = await db.Set<Booking>().SingleAsync(b => b.Id == bookingId);
        if (booking.TravelDate is null)
            throw new InvalidOperationException(
                $"No se puede confirmar la reserva '{bookingId}' porque no tiene fecha de viaje."
            );

        booking.Confirm(hasTourLine: true);
        await db.SaveChangesAsync();
    }

    /// <summary>Proveedor persona natural; su nombre visible es "{firstName} Proveedor".</summary>
    public async Task<Guid> SeedSupplierAsync(string firstName)
    {
        var seq = NextSequence();
        await using var db = CreateContext();

        var person = new NaturalPerson(firstName, IdDocumentType.Dni, $"3{seq:D7}", "Proveedor");
        db.Set<Person>().Add(person);
        await db.SaveChangesAsync();

        var supplier = new Supplier(person.Id, SupplierCategoryId);
        db.Set<Supplier>().Add(supplier);
        await db.SaveChangesAsync();

        return supplier.Id;
    }

    /// <summary>Servicio del catálogo con su nombre por locale (el nombre vive en i18n).</summary>
    public async Task<Guid> SeedServiceAsync(params (string Locale, string Name)[] names)
    {
        await using var db = CreateContext();

        var service = Service.Create();
        db.Set<Service>().Add(service);
        foreach (var (locale, name) in names)
            db.Set<EntityTranslation>()
                .Add(
                    new EntityTranslation(
                        CatalogEntityTypes.Service,
                        service.Id,
                        locale,
                        "name",
                        name
                    )
                );
        await db.SaveChangesAsync();

        return service.Id;
    }

    /// <summary>Día del itinerario; con <paramref name="bookingItemId"/> es un día traído por esa línea de tour.</summary>
    public async Task<Guid> SeedDayAsync(Guid bookingId, int dayNumber, Guid? bookingItemId = null)
    {
        await using var db = CreateContext();

        var day = new BookingItinerary(
            bookingId,
            bookingItemId,
            dayNumber,
            $"Día {dayNumber}",
            null
        );
        db.Set<BookingItinerary>().Add(day);
        await db.SaveChangesAsync();

        return day.Id;
    }

    /// <summary>
    /// Costo de un día. Para FREE pasar <c>unitPrice: null</c> y <c>currencyId: null</c> (la
    /// entidad lo exige).
    /// </summary>
    public async Task<Guid> SeedCostAsync(
        Guid dayId,
        Guid serviceId,
        Guid? supplierId,
        Guid? currencyId,
        string billingUnit = "PER_PERSON",
        decimal quantity = 2m,
        decimal? unitPrice = 50m
    )
    {
        await using var db = CreateContext();

        var cost = new BookingItineraryCost(
            dayId,
            serviceId,
            supplierId,
            billingUnit,
            quantity,
            unitPrice,
            currencyId
        );
        db.Set<BookingItineraryCost>().Add(cost);
        await db.SaveChangesAsync();

        return cost.Id;
    }

    /// <summary>
    /// Línea de tour de la reserva (tour + su única variante). Sin plantilla de itinerario: "volver
    /// a la plantilla" borra los días de la línea y no copia ninguno.
    /// </summary>
    public async Task<Guid> SeedTourLineAsync(Guid bookingId)
    {
        await using var db = CreateContext();

        var tour = new Tour(days: 2, nights: 1);
        db.Set<Tour>().Add(tour);
        await db.SaveChangesAsync();

        var variant = new TourVariant(tour.Id, []);
        db.Set<TourVariant>().Add(variant);
        await db.SaveChangesAsync();

        var item = BookingItem.ForVariant(
            bookingId,
            tour.Id,
            "Tour de prueba",
            variant.Id,
            "Única",
            2,
            LinePrice.Same(100m, "USD"),
            sortOrder: 0
        );
        db.Set<BookingItem>().Add(item);
        await db.SaveChangesAsync();

        return item.Id;
    }

    /// <summary>
    /// Orden armada directo con el dominio, sin pasar por la generación: una línea sin costo de la
    /// venta por <paramref name="total"/>, llevada a <paramref name="status"/> (CANCELLED: enviada
    /// y después anulada). El código <c>OC-T-…</c> no cuenta para la secuencia <c>OC-AAAA-NNNN</c>.
    /// </summary>
    public async Task<Guid> SeedOrderAsync(
        Guid bookingId,
        Guid supplierId,
        Guid currencyId,
        decimal total,
        string status,
        DateOnly? paymentDueDate = null
    )
    {
        var serviceId = await SeedServiceAsync(("es", "Servicio"));
        await using var db = CreateContext();

        var order = new PurchaseOrder(
            $"OC-T-{NextSequence():D6}",
            bookingId,
            supplierId,
            currencyId
        );
        order.AddLine(null, serviceId, "Servicio", 1, null, "PER_LOT", 1m, total);
        order.UpdateDetails(null, paymentDueDate);
        if (status != PurchaseOrder.StatusDraft)
            order.Send();
        if (status == PurchaseOrder.StatusConfirmed)
            order.Confirm("RES-T");
        if (status == PurchaseOrder.StatusCancelled)
            order.Cancel("Anulada en la prueba");
        db.Set<PurchaseOrder>().Add(order);
        await db.SaveChangesAsync();

        return order.Id;
    }

    /// <summary>
    /// Pago guardado directo, sin el tope del caso de uso. <paramref name="voided"/> lo deja anulado.
    /// </summary>
    public async Task<Guid> SeedPaymentAsync(Guid orderId, decimal amount, bool voided = false)
    {
        await using var db = CreateContext();

        var payment = SupplierPayment.Register(
            orderId,
            amount,
            new DateTimeOffset(2026, 11, 20, 15, 0, 0, TimeSpan.Zero),
            SupplierPaymentMethod.Transfer
        );
        if (voided)
            payment.Void("Anulado en la prueba");
        db.Set<SupplierPayment>().Add(payment);
        await db.SaveChangesAsync();

        return payment.Id;
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using var db = CreateContext();
        await db.Database.MigrateAsync();

        var spanish = new Language("es", "Español");
        var english = new Language("en", "English");
        var usd = new Currency("USD", "Dólar estadounidense", "$");
        var pen = new Currency("PEN", "Sol peruano", "S/");
        var category = new SupplierCategory("Hoteles");
        db.Set<Language>().AddRange(spanish, english);
        db.Set<Currency>().AddRange(usd, pen);
        db.Set<SupplierCategory>().Add(category);
        await db.SaveChangesAsync();

        SpanishId = spanish.Id;
        EnglishId = english.Id;
        UsdId = usd.Id;
        PenId = pen.Id;
        SupplierCategoryId = category.Id;

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = ConnectionString,
                }
            )
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddInfrastructure(configuration);
        _services = services.BuildServiceProvider();
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _container.DisposeAsync();
    }
}

[CollectionDefinition(nameof(PurchasesCollection))]
public sealed class PurchasesCollection : ICollectionFixture<PurchasesFixture>;
