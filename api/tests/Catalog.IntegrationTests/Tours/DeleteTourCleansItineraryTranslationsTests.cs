using Catalog.Application.Itineraries.Commands;
using Catalog.Application.Tours.Commands;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Catalog.Infrastructure.Repositories;
using I18n.Application.Services;
using I18n.Domain.Entities;
using I18n.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Outbox;
using Storage.Domain.Events;
using Storage.Infrastructure.Interceptors;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace Catalog.IntegrationTests.Tours;

/// <summary>
/// catalog.itineraries cascadea desde catalog.tours, pero i18n.entity_translations es polimórfica
/// y no tiene FK: la cascada de Postgres no la alcanza. Sin la limpieza explícita en DeleteTour,
/// el título y el relato de cada día quedan colgados para siempre y sin forma de asociarlos.
/// </summary>
[Collection(nameof(PostgresCollection))]
public sealed class DeleteTourCleansItineraryTranslationsTests(PostgresFixture fixture)
{
    private static IEntityTranslationSync Sync(ApplicationDbContext db) =>
        new EntityTranslationSync(new EntityTranslationRepository(db));

    private static Task<List<EntityTranslation>> ItineraryTextsOf(
        ApplicationDbContext db,
        IReadOnlyCollection<Guid> ids
    ) =>
        db.Set<EntityTranslation>()
            .Where(e => e.EntityType == CatalogEntityTypes.Itinerary && ids.Contains(e.EntityId))
            .ToListAsync();

    [Fact]
    public async Task Delete_borra_las_traducciones_de_los_dias_que_cascadean()
    {
        await fixture.ResetToursAsync();

        Guid tourId;
        await using (var db = fixture.CreateContext())
        {
            var handler = new CreateTourCommandHandler(
                db,
                new CreateTourCommandValidator(),
                new TourRepository(db),
                Sync(db)
            );
            tourId = (
                await handler.Handle(
                    new CreateTourCommand("Salkantay", "Cinco días", 5, 4),
                    default
                )
            ).Id;
        }

        var dayIds = new List<Guid>();
        foreach (
            var (day, title) in new[] { (1, "Cusco – Soraypampa"), (2, "Salkantay – Chaullay") }
        )
        {
            await using var db = fixture.CreateContext();
            var handler = new CreateItineraryCommandHandler(
                db,
                new CreateItineraryCommandValidator(),
                new ItineraryRepository(db),
                new TourRepository(db),
                Sync(db)
            );
            var response = await handler.Handle(
                new CreateItineraryCommand(tourId, day, title, $"Relato del día {day}."),
                default
            );
            dayIds.Add(response.Id);
        }

        // Dos días × (title + description) = cuatro filas antes de borrar.
        await using (var seeded = fixture.CreateContext())
            Assert.Equal(4, (await ItineraryTextsOf(seeded, dayIds)).Count);

        await using (var db = fixture.CreateContext())
        {
            var handler = new DeleteTourCommandHandler(
                db,
                new DeleteTourCommandValidator(),
                new TourRepository(db),
                new ItineraryRepository(db),
                new TourImageRepository(db),
                Sync(db)
            );
            await handler.Handle(new DeleteTourCommand(tourId), default);
        }

        await using var verify = fixture.CreateContext();

        // La cascada de Postgres se llevó los días...
        Assert.Empty(await verify.Set<Itinerary>().Where(i => i.TourId == tourId).ToListAsync());

        // ...y el handler se llevó su texto, que la cascada no alcanza. Ésta es la aserción que
        // falla antes del arreglo: quedan las cuatro filas huérfanas.
        Assert.Empty(await ItineraryTextsOf(verify, dayIds));

        Assert.Empty(
            await verify
                .Set<EntityTranslation>()
                .Where(e => e.EntityType == CatalogEntityTypes.Tour && e.EntityId == tourId)
                .ToListAsync()
        );
    }

    [Fact]
    public async Task Delete_borra_las_traducciones_de_las_imagenes_que_cascadean()
    {
        await fixture.ResetToursAsync();

        Guid tourId;
        var imageIds = new List<Guid>();
        await using (var db = fixture.CreateContext())
        {
            var tour = new Catalog.Domain.Entities.Tour(3, 2);
            tourId = tour.Id;
            db.Add(tour);

            foreach (var name in new[] { "a.jpg", "b.jpg" })
            {
                var image = new Catalog.Domain.Entities.TourImage(
                    tour.Id,
                    new Storage.Domain.ValueObjects.StoredFile(
                        $"https://cdn.test/tours/{tour.Id}/images/{name}",
                        name
                    ),
                    imageIds.Count
                );
                imageIds.Add(image.Id);
                db.Add(image);
                db.Add(
                    new EntityTranslation(
                        CatalogEntityTypes.TourImage,
                        image.Id,
                        "es",
                        "altText",
                        $"Alt de {name}"
                    )
                );
            }

            await db.SaveChangesAsync();
        }

        await using (var db = fixture.CreateContext())
        {
            var handler = new DeleteTourCommandHandler(
                db,
                new DeleteTourCommandValidator(),
                new TourRepository(db),
                new ItineraryRepository(db),
                new TourImageRepository(db),
                Sync(db)
            );
            await handler.Handle(new DeleteTourCommand(tourId), default);
        }

        await using var verify = fixture.CreateContext();

        // La cascada de Postgres se llevó las imágenes...
        Assert.Empty(
            await verify
                .Set<Catalog.Domain.Entities.TourImage>()
                .Where(i => i.TourId == tourId)
                .ToListAsync()
        );

        // ...y el handler se llevó su alt, que la cascada no alcanza. Ésta es la aserción que falla
        // antes del arreglo: quedan las dos filas huérfanas.
        Assert.Empty(
            await verify
                .Set<EntityTranslation>()
                .Where(e =>
                    e.EntityType == CatalogEntityTypes.TourImage && imageIds.Contains(e.EntityId)
                )
                .ToListAsync()
        );
    }

    /// <summary>
    /// El ChangeTracker sólo ve <c>Deleted</c> lo que el handler carga explícitamente: si
    /// DeleteTour vuelve a resolver las imágenes con un método AsNoTracking (como
    /// FindIdsByTourAsync), esta prueba lo detecta, porque OrphanedFileCleanupInterceptor jamás ve
    /// esas filas y no encola nada.
    /// </summary>
    [Fact]
    public async Task Delete_encola_los_blobs_de_las_imagenes_en_el_outbox()
    {
        await fixture.ResetToursAsync();

        Guid tourId;
        var urls = new List<string>();
        await using (var db = fixture.CreateContext())
        {
            var tour = new Catalog.Domain.Entities.Tour(3, 2);
            tourId = tour.Id;
            db.Add(tour);

            var sortOrder = 0;
            foreach (var name in new[] { "a.jpg", "b.jpg" })
            {
                var url = $"https://cdn.test/tours/{tour.Id}/images/{name}";
                urls.Add(url);
                db.Add(
                    new Catalog.Domain.Entities.TourImage(
                        tour.Id,
                        new Storage.Domain.ValueObjects.StoredFile(url, name),
                        sortOrder++
                    )
                );
            }

            await db.SaveChangesAsync();
        }

        // El interceptor no lo agrega fixture.CreateContext() (no lo necesita ningún otro test de
        // esta colección); acá se arma a mano el mismo DbContextOptions que usa el host, más el
        // interceptor bajo prueba.
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(fixture.ConnectionString)
            .AddInterceptors(new OrphanedFileCleanupInterceptor())
            .Options;

        await using (var db = new ApplicationDbContext(options))
        {
            var handler = new DeleteTourCommandHandler(
                db,
                new DeleteTourCommandValidator(),
                new TourRepository(db),
                new ItineraryRepository(db),
                new TourImageRepository(db),
                Sync(db)
            );
            await handler.Handle(new DeleteTourCommand(tourId), default);
        }

        await using var verify = fixture.CreateContext();

        var messages = await verify
            .Set<OutboxMessage>()
            .Where(m => m.Type == OrphanedFilesEvent.Type)
            .ToListAsync();

        // Falla antes del arreglo: DeleteTour cargaba las imágenes con FindIdsByTourAsync
        // (AsNoTracking, proyectada a Guid), así que nunca quedaban en el ChangeTracker como
        // Deleted y el interceptor no encolaba nada — el bucket se queda con los objetos para
        // siempre, en URLs públicas.
        Assert.Contains(messages, m => urls.All(url => m.Payload.Contains(url)));
    }
}
