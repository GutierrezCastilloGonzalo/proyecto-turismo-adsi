using Catalog.Application.Recommendations.Commands;
using Catalog.Application.Services.Commands;
using Catalog.Application.Tours.Commands;
using Catalog.Domain.Entities;
using Catalog.Infrastructure.Repositories;
using I18n.Application.Services;
using I18n.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace Catalog.IntegrationTests.TourLinks;

/// <summary>
/// Las FK de tour_services y tour_recommendations hacia los catálogos maestros son RESTRICT, no
/// CASCADE como declara database/schema.sql. Es una decisión de diseño que vive entera en una
/// constraint: si alguien la cambia a Cascade, nada en C# se rompe y el borrado de un servicio
/// mutaría en silencio la ficha de todos los tours que lo declaraban.
/// </summary>
[Collection(nameof(PostgresCollection))]
public sealed class CatalogDeleteRestrictTests(PostgresFixture fixture)
{
    private static IEntityTranslationSync Sync(ApplicationDbContext db) =>
        new EntityTranslationSync(new EntityTranslationRepository(db));

    private static async Task<Guid> CreateTourAsync(PostgresFixture fixture)
    {
        await using var db = fixture.CreateContext();
        var handler = new CreateTourCommandHandler(
            db,
            new CreateTourCommandValidator(),
            new TourRepository(db),
            Sync(db)
        );
        var response = await handler.Handle(
            new CreateTourCommand("Salkantay", null, 5, 4),
            default
        );
        return response.Id;
    }

    private static async Task<Guid> CreateServiceAsync(PostgresFixture fixture, string name)
    {
        await using var db = fixture.CreateContext();
        var handler = new CreateServiceCommandHandler(
            db,
            new CreateServiceCommandValidator(),
            new ServiceRepository(db),
            Sync(db)
        );
        var response = await handler.Handle(new CreateServiceCommand(name), default);
        return response.Id;
    }

    private static async Task LinkServiceAsync(PostgresFixture fixture, Guid tourId, Guid serviceId)
    {
        await using var db = fixture.CreateContext();
        db.Set<TourService>().Add(new TourService(tourId, serviceId, true));
        await db.SaveChangesAsync();
    }

    private static async Task<Guid> CreateRecommendationAsync(PostgresFixture fixture, string name)
    {
        await using var db = fixture.CreateContext();
        var handler = new CreateRecommendationCommandHandler(
            db,
            new CreateRecommendationCommandValidator(),
            new RecommendationRepository(db),
            Sync(db)
        );
        var response = await handler.Handle(new CreateRecommendationCommand(name), default);
        return response.Id;
    }

    private static async Task LinkRecommendationAsync(
        PostgresFixture fixture,
        Guid tourId,
        Guid recommendationId
    )
    {
        await using var db = fixture.CreateContext();
        db.Set<TourRecommendation>().Add(new TourRecommendation(tourId, recommendationId));
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task No_se_puede_borrar_un_servicio_declarado_por_un_tour()
    {
        await fixture.ResetTourLinksAsync();

        var tourId = await CreateTourAsync(fixture);
        var serviceId = await CreateServiceAsync(fixture, "Entrada a Machu Picchu");
        await LinkServiceAsync(fixture, tourId, serviceId);

        await using var db = fixture.CreateContext();
        var handler = new DeleteServiceCommandHandler(
            db,
            new DeleteServiceCommandValidator(),
            new ServiceRepository(db),
            Sync(db)
        );

        var ex = await Assert.ThrowsAsync<DbUpdateException>(() =>
            handler.Handle(new DeleteServiceCommand(serviceId), default)
        );

        // El nombre exacto importa: es la clave con la que ForeignKeyDeleteConstraintMap traduce
        // el 23503 a un mensaje legible. Si se renombra, este test y el mapa se rompen juntos.
        var pg = Assert.IsType<PostgresException>(ex.InnerException);
        Assert.Equal("23503", pg.SqlState);
        Assert.Equal("tour_services_service_fkey", pg.ConstraintName);
    }

    [Fact]
    public async Task Un_servicio_libre_se_borra_sin_problema()
    {
        await fixture.ResetTourLinksAsync();

        var serviceId = await CreateServiceAsync(fixture, "Servicio sin usar");

        await using (var db = fixture.CreateContext())
        {
            var handler = new DeleteServiceCommandHandler(
                db,
                new DeleteServiceCommandValidator(),
                new ServiceRepository(db),
                Sync(db)
            );
            await handler.Handle(new DeleteServiceCommand(serviceId), default);
        }

        await using var verify = fixture.CreateContext();
        Assert.Null(await verify.Set<Service>().FirstOrDefaultAsync(s => s.Id == serviceId));
    }

    [Fact]
    public async Task No_se_puede_borrar_una_recomendacion_declarada_por_un_tour()
    {
        await fixture.ResetTourLinksAsync();

        var tourId = await CreateTourAsync(fixture);
        var recommendationId = await CreateRecommendationAsync(fixture, "Llevar bloqueador solar");
        await LinkRecommendationAsync(fixture, tourId, recommendationId);

        await using var db = fixture.CreateContext();
        var handler = new DeleteRecommendationCommandHandler(
            db,
            new DeleteRecommendationCommandValidator(),
            new RecommendationRepository(db),
            Sync(db)
        );

        var ex = await Assert.ThrowsAsync<DbUpdateException>(() =>
            handler.Handle(new DeleteRecommendationCommand(recommendationId), default)
        );

        // El nombre exacto importa: es la clave con la que ForeignKeyDeleteConstraintMap traduce
        // el 23503 a un mensaje legible. Si se renombra, este test y el mapa se rompen juntos.
        var pg = Assert.IsType<PostgresException>(ex.InnerException);
        Assert.Equal("23503", pg.SqlState);
        Assert.Equal("tour_recommendations_recommendation_fkey", pg.ConstraintName);
    }

    [Fact]
    public async Task Una_recomendacion_libre_se_borra_sin_problema()
    {
        await fixture.ResetTourLinksAsync();

        var recommendationId = await CreateRecommendationAsync(fixture, "Recomendación sin usar");

        await using (var db = fixture.CreateContext())
        {
            var handler = new DeleteRecommendationCommandHandler(
                db,
                new DeleteRecommendationCommandValidator(),
                new RecommendationRepository(db),
                Sync(db)
            );
            await handler.Handle(new DeleteRecommendationCommand(recommendationId), default);
        }

        await using var verify = fixture.CreateContext();
        Assert.Null(
            await verify.Set<Recommendation>().FirstOrDefaultAsync(r => r.Id == recommendationId)
        );
    }

    [Fact]
    public async Task Borrar_el_tour_si_arrastra_sus_vinculos()
    {
        await fixture.ResetTourLinksAsync();

        var tourId = await CreateTourAsync(fixture);
        var serviceId = await CreateServiceAsync(fixture, "Guiado día 1");
        await LinkServiceAsync(fixture, tourId, serviceId);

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
        Assert.Empty(await verify.Set<TourService>().Where(x => x.TourId == tourId).ToListAsync());
        // El servicio sobrevive: la cascada va del tour al vínculo, no del vínculo al catálogo.
        Assert.NotNull(await verify.Set<Service>().FirstOrDefaultAsync(s => s.Id == serviceId));
    }
}
