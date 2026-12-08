using Catalog.Application.Tours.Commands;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Catalog.Infrastructure.Repositories;
using I18n.Application.Services;
using I18n.Domain.Entities;
using I18n.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace Catalog.IntegrationTests.Tours;

/// <summary>
/// Tours es el primer consumidor real de IEntityTranslationSync. Estos tests ejercen el contrato
/// de I18n de punta a punta por primera vez, contra Postgres real.
/// </summary>
[Collection(nameof(PostgresCollection))]
public sealed class TourTranslationSyncTests(PostgresFixture fixture)
{
    private static IEntityTranslationSync Sync(ApplicationDbContext db) =>
        new EntityTranslationSync(new EntityTranslationRepository(db));

    private static CreateTourCommandHandler CreateHandler(ApplicationDbContext db) =>
        new(db, new CreateTourCommandValidator(), new TourRepository(db), Sync(db));

    private static Task<List<EntityTranslation>> TextsOf(ApplicationDbContext db, Guid tourId) =>
        db.Set<EntityTranslation>()
            .Where(e => e.EntityType == CatalogEntityTypes.Tour && e.EntityId == tourId)
            .ToListAsync();

    [Fact]
    public async Task Create_escribe_el_tour_y_sus_dos_filas_es_en_la_misma_transaccion()
    {
        await fixture.ResetToursAsync();

        Guid id;
        await using (var db = fixture.CreateContext())
        {
            var response = await CreateHandler(db)
                .Handle(new CreateTourCommand("Machu Picchu", "Cuatro días", 4, 3), default);
            id = response.Id;
            Assert.Equal("Machu Picchu", response.Name);
        }

        await using var verify = fixture.CreateContext();
        Assert.NotNull(await verify.Set<Tour>().FirstOrDefaultAsync(t => t.Id == id));

        var texts = await TextsOf(verify, id);
        Assert.Equal(2, texts.Count);
        Assert.All(texts, t => Assert.Equal("es", t.Locale));
        Assert.Equal("Machu Picchu", texts.Single(t => t.Field == "name").Value);
        Assert.Equal("Cuatro días", texts.Single(t => t.Field == "description").Value);
    }

    [Fact]
    public async Task Create_sin_descripcion_no_crea_la_fila_de_description()
    {
        await fixture.ResetToursAsync();

        Guid id;
        await using (var db = fixture.CreateContext())
            id = (
                await CreateHandler(db).Handle(new CreateTourCommand("Cusco", null, 2, 1), default)
            ).Id;

        await using var verify = fixture.CreateContext();
        var texts = await TextsOf(verify, id);
        Assert.Single(texts);
        Assert.Equal("name", texts[0].Field);
    }

    [Fact]
    public async Task Update_con_descripcion_vacia_borra_la_fila_existente()
    {
        await fixture.ResetToursAsync();

        Guid id;
        await using (var db = fixture.CreateContext())
            id = (
                await CreateHandler(db)
                    .Handle(new CreateTourCommand("Cusco", "Con descripción", 2, 1), default)
            ).Id;

        await using (var db = fixture.CreateContext())
        {
            var handler = new UpdateTourCommandHandler(
                db,
                new UpdateTourCommandValidator(),
                new TourRepository(db),
                Sync(db)
            );
            await handler.Handle(new UpdateTourCommand(id, "Cusco City", "", 3, 2), default);
        }

        await using var verify = fixture.CreateContext();
        var texts = await TextsOf(verify, id);
        Assert.Single(texts);
        Assert.Equal("name", texts[0].Field);
        Assert.Equal("Cusco City", texts[0].Value);
    }

    /// <summary>
    /// La tabla es polimórfica: no hay FK ni cascada. Si el handler no limpia, quedan huérfanas.
    /// Se siembra una fila 'en' a mano para verificar que se borran TODOS los locales.
    /// </summary>
    [Fact]
    public async Task Delete_borra_el_tour_y_todas_sus_traducciones_incluido_el_ingles()
    {
        await fixture.ResetToursAsync();

        Guid id;
        await using (var db = fixture.CreateContext())
            id = (
                await CreateHandler(db)
                    .Handle(new CreateTourCommand("Machu Picchu", "Cuatro días", 4, 3), default)
            ).Id;

        await using (var db = fixture.CreateContext())
        {
            db.Set<EntityTranslation>()
                .Add(
                    new EntityTranslation(CatalogEntityTypes.Tour, id, "en", "name", "Machu Picchu")
                );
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
            await handler.Handle(new DeleteTourCommand(id), default);
        }

        await using var verify = fixture.CreateContext();
        Assert.Null(await verify.Set<Tour>().FirstOrDefaultAsync(t => t.Id == id));
        Assert.Empty(await TextsOf(verify, id));
    }

    [Fact]
    public async Task Archivar_no_toca_las_traducciones()
    {
        await fixture.ResetToursAsync();

        Guid id;
        await using (var db = fixture.CreateContext())
            id = (
                await CreateHandler(db)
                    .Handle(new CreateTourCommand("Valle Sagrado", "Un día", 1, 0), default)
            ).Id;

        await using (var db = fixture.CreateContext())
        {
            var handler = new DeactivateTourCommandHandler(
                db,
                new DeactivateTourCommandValidator(),
                new TourRepository(db)
            );
            await handler.Handle(new DeactivateTourCommand(id), default);
        }

        await using var verify = fixture.CreateContext();
        Assert.False((await verify.Set<Tour>().SingleAsync(t => t.Id == id)).IsActive);
        Assert.Equal(2, (await TextsOf(verify, id)).Count);
    }
}
