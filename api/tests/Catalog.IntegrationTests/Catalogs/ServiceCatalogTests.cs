using Catalog.Application.Services.Commands;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Catalog.Infrastructure.Repositories;
using I18n.Application.Services;
using I18n.Domain.Entities;
using I18n.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace Catalog.IntegrationTests.Catalogs;

[Collection(nameof(PostgresCollection))]
public sealed class ServiceCatalogTests(PostgresFixture fixture)
{
    private static IEntityTranslationSync Sync(ApplicationDbContext db) =>
        new EntityTranslationSync(new EntityTranslationRepository(db));

    private static CreateServiceCommandHandler CreateHandler(ApplicationDbContext db) =>
        new(db, new CreateServiceCommandValidator(), new ServiceRepository(db), Sync(db));

    private static Task<List<EntityTranslation>> TextsOf(ApplicationDbContext db, Guid id) =>
        db.Set<EntityTranslation>()
            .Where(e => e.EntityType == CatalogEntityTypes.Service && e.EntityId == id)
            .ToListAsync();

    private async Task<Guid> CreateAsync(string name)
    {
        await using var db = fixture.CreateContext();
        var response = await CreateHandler(db).Handle(new CreateServiceCommand(name), default);
        return response.Id;
    }

    [Fact]
    public async Task Create_escribe_el_servicio_y_su_fila_es_en_la_misma_transaccion()
    {
        await fixture.ResetNamedCatalogsAsync();

        var id = await CreateAsync("Entrada a Machu Picchu");

        await using var verify = fixture.CreateContext();
        Assert.NotNull(await verify.Set<Service>().FirstOrDefaultAsync(s => s.Id == id));

        var texts = await TextsOf(verify, id);
        Assert.Single(texts);
        Assert.Equal("name", texts[0].Field);
        Assert.Equal("es", texts[0].Locale);
        Assert.Equal("Entrada a Machu Picchu", texts[0].Value);
    }

    /// <summary>
    /// El registry declara sólo 'name' para Service. UpsertAdminLocaleAsync itera sobre los campos
    /// declarados, así que un 'description' se descarta EN SILENCIO: sin excepción y sin fila.
    /// No es un bug, es el diseño opt-in — pero falla callado, así que queda cubierto.
    /// </summary>
    [Fact]
    public async Task Un_campo_no_declarado_se_descarta_sin_crear_fila()
    {
        await fixture.ResetNamedCatalogsAsync();

        var id = await CreateAsync("Guiado en Cusco");

        await using (var db = fixture.CreateContext())
        {
            await Sync(db)
                .UpsertAdminLocaleAsync(
                    CatalogEntityTypes.Service,
                    id,
                    TranslationFieldValues.NameDescription("Guiado en Cusco", "No debe persistir"),
                    default
                );
            await db.SaveChangesAsync();
        }

        await using var verify = fixture.CreateContext();
        var texts = await TextsOf(verify, id);
        Assert.Single(texts);
        Assert.Equal("name", texts[0].Field);
        Assert.DoesNotContain(texts, t => t.Field == "description");
    }

    [Fact]
    public async Task Update_cambia_el_nombre_sin_duplicar_filas()
    {
        await fixture.ResetNamedCatalogsAsync();

        var id = await CreateAsync("Traslado");

        await using (var db = fixture.CreateContext())
        {
            var handler = new UpdateServiceCommandHandler(
                db,
                new UpdateServiceCommandValidator(),
                new ServiceRepository(db),
                Sync(db)
            );
            await handler.Handle(new UpdateServiceCommand(id, "Traslado aeropuerto"), default);
        }

        await using var verify = fixture.CreateContext();
        var texts = await TextsOf(verify, id);
        Assert.Single(texts);
        Assert.Equal("Traslado aeropuerto", texts[0].Value);
        Assert.NotNull((await verify.Set<Service>().SingleAsync(s => s.Id == id)).UpdatedAt);
    }

    [Fact]
    public async Task Delete_borra_el_servicio_y_todas_sus_traducciones_incluido_el_ingles()
    {
        await fixture.ResetNamedCatalogsAsync();

        var id = await CreateAsync("Almuerzo buffet");

        await using (var db = fixture.CreateContext())
        {
            db.Set<EntityTranslation>()
                .Add(
                    new EntityTranslation(
                        CatalogEntityTypes.Service,
                        id,
                        "en",
                        "name",
                        "Buffet lunch"
                    )
                );
            await db.SaveChangesAsync();
        }

        await using (var db = fixture.CreateContext())
        {
            var handler = new DeleteServiceCommandHandler(
                db,
                new DeleteServiceCommandValidator(),
                new ServiceRepository(db),
                Sync(db)
            );
            await handler.Handle(new DeleteServiceCommand(id), default);
        }

        await using var verify = fixture.CreateContext();
        Assert.Null(await verify.Set<Service>().FirstOrDefaultAsync(s => s.Id == id));
        Assert.Empty(await TextsOf(verify, id));
    }

    [Fact]
    public async Task Archivar_no_toca_las_traducciones()
    {
        await fixture.ResetNamedCatalogsAsync();

        var id = await CreateAsync("Tren a Aguas Calientes");

        await using (var db = fixture.CreateContext())
        {
            var handler = new DeactivateServiceCommandHandler(
                db,
                new DeactivateServiceCommandValidator(),
                new ServiceRepository(db)
            );
            await handler.Handle(new DeactivateServiceCommand(id), default);
        }

        await using var verify = fixture.CreateContext();
        Assert.False((await verify.Set<Service>().SingleAsync(s => s.Id == id)).IsActive);
        Assert.Single(await TextsOf(verify, id));
    }
}
