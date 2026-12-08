using Catalog.Application;
using Catalog.Application.Itineraries.Commands;
using Catalog.Application.Itineraries.Queries;
using Catalog.Application.Tours.Commands;
using Catalog.Domain.Repositories;
using Catalog.Infrastructure.Repositories;
using I18n.Application;
using I18n.Application.Services;
using I18n.Domain.Repositories;
using I18n.Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace Catalog.IntegrationTests.Itineraries;

/// <summary>
/// Cubre las guardas de negocio de los handlers de itinerario que no tenían cobertura: día
/// duplicado, ownership cruzado entre tours, tour archivado y la auto-exclusión de excludeId.
/// Son reglas de negocio con Postgres real detrás, no shape de input (eso ya lo cubre
/// ItineraryValidatorTests en Catalog.UnitTests).
/// </summary>
[Collection(nameof(PostgresCollection))]
public sealed class ItineraryHandlerGuardTests(PostgresFixture fixture)
{
    private static IEntityTranslationSync Sync(ApplicationDbContext db) =>
        new EntityTranslationSync(new EntityTranslationRepository(db));

    private static ITourRepository Tours(ApplicationDbContext db) => new TourRepository(db);

    private static IItineraryRepository Itineraries(ApplicationDbContext db) =>
        new ItineraryRepository(db);

    private static CreateTourCommandHandler CreateTourHandler(ApplicationDbContext db) =>
        new(db, new CreateTourCommandValidator(), Tours(db), Sync(db));

    private static DeactivateTourCommandHandler DeactivateTourHandler(ApplicationDbContext db) =>
        new(db, new DeactivateTourCommandValidator(), Tours(db));

    private static CreateItineraryCommandHandler CreateItineraryHandler(ApplicationDbContext db) =>
        new(db, new CreateItineraryCommandValidator(), Itineraries(db), Tours(db), Sync(db));

    private static UpdateItineraryCommandHandler UpdateItineraryHandler(ApplicationDbContext db) =>
        new(db, new UpdateItineraryCommandValidator(), Itineraries(db), Tours(db), Sync(db));

    private static DeleteItineraryCommandHandler DeleteItineraryHandler(ApplicationDbContext db) =>
        new(db, new DeleteItineraryCommandValidator(), Itineraries(db), Sync(db));

    private static async Task<Guid> CreateTourAsync(PostgresFixture fixture)
    {
        await using var db = fixture.CreateContext();
        var response = await CreateTourHandler(db)
            .Handle(new CreateTourCommand("Cusco", null, 3, 2), default);
        return response.Id;
    }

    /// <summary>
    /// GetItineraryByIdQueryHandler necesita ISender (compone el texto vía MediatR), así que a
    /// diferencia de los handlers de arriba no se puede instanciar a mano: se arma el mismo
    /// contenedor mínimo que TourListingCompositionTests.
    /// </summary>
    private ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();

        services.AddLogging();

        services.AddDbContext<ApplicationDbContext>(o => o.UseNpgsql(fixture.ConnectionString));
        services.AddScoped<DbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());

        services.AddCatalogApplication();
        services.AddI18nApplication();
        services.AddScoped<IItineraryRepository, ItineraryRepository>();
        services.AddScoped<IEntityTranslationRepository, EntityTranslationRepository>();

        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Create_con_dia_repetido_en_el_mismo_tour_lanza_ConflictException()
    {
        await fixture.ResetToursAsync();
        var tourId = await CreateTourAsync(fixture);

        await using (var db = fixture.CreateContext())
            await CreateItineraryHandler(db)
                .Handle(new CreateItineraryCommand(tourId, 1, "Día 1", null), default);

        await using var second = fixture.CreateContext();
        await Assert.ThrowsAsync<ConflictException>(() =>
            CreateItineraryHandler(second)
                .Handle(new CreateItineraryCommand(tourId, 1, "Día 1 otra vez", null), default)
        );
    }

    [Fact]
    public async Task Update_a_traves_de_otro_tour_lanza_NotFoundException()
    {
        await fixture.ResetToursAsync();
        var ownerTourId = await CreateTourAsync(fixture);
        var otherTourId = await CreateTourAsync(fixture);

        Guid itineraryId;
        await using (var db = fixture.CreateContext())
            itineraryId = (
                await CreateItineraryHandler(db)
                    .Handle(new CreateItineraryCommand(ownerTourId, 1, "Día 1", null), default)
            ).Id;

        await using var db2 = fixture.CreateContext();
        await Assert.ThrowsAsync<NotFoundException>(() =>
            UpdateItineraryHandler(db2)
                .Handle(
                    new UpdateItineraryCommand(otherTourId, itineraryId, 1, "Día 1", null),
                    default
                )
        );
    }

    [Fact]
    public async Task Delete_a_traves_de_otro_tour_lanza_NotFoundException()
    {
        await fixture.ResetToursAsync();
        var ownerTourId = await CreateTourAsync(fixture);
        var otherTourId = await CreateTourAsync(fixture);

        Guid itineraryId;
        await using (var db = fixture.CreateContext())
            itineraryId = (
                await CreateItineraryHandler(db)
                    .Handle(new CreateItineraryCommand(ownerTourId, 1, "Día 1", null), default)
            ).Id;

        await using var db2 = fixture.CreateContext();
        await Assert.ThrowsAsync<NotFoundException>(() =>
            DeleteItineraryHandler(db2)
                .Handle(new DeleteItineraryCommand(otherTourId, itineraryId), default)
        );
    }

    /// <summary>
    /// Misma guarda de pertenencia que Update/Delete, pero en el path de lectura: es el que más
    /// fácil se "simplifica" a futuro (una lectura por lookup del id solo, sin validar el tour de
    /// la URL), y ahí es donde el error deja de ser un 404 y pasa a ser una fuga de datos.
    /// </summary>
    [Fact]
    public async Task GetById_a_traves_de_otro_tour_lanza_NotFoundException()
    {
        await fixture.ResetToursAsync();
        var ownerTourId = await CreateTourAsync(fixture);
        var otherTourId = await CreateTourAsync(fixture);

        Guid itineraryId;
        await using (var db = fixture.CreateContext())
            itineraryId = (
                await CreateItineraryHandler(db)
                    .Handle(new CreateItineraryCommand(ownerTourId, 1, "Día 1", null), default)
            ).Id;

        await using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            sender.Send(new GetItineraryByIdQuery(otherTourId, itineraryId))
        );
    }

    [Fact]
    public async Task Create_en_un_tour_archivado_lanza_ConflictException()
    {
        await fixture.ResetToursAsync();
        var tourId = await CreateTourAsync(fixture);

        await using (var db = fixture.CreateContext())
            await DeactivateTourHandler(db).Handle(new DeactivateTourCommand(tourId), default);

        await using var db2 = fixture.CreateContext();
        await Assert.ThrowsAsync<ConflictException>(() =>
            CreateItineraryHandler(db2)
                .Handle(new CreateItineraryCommand(tourId, 1, "Día 1", null), default)
        );
    }

    /// <summary>
    /// excludeId es el propio día: guardar sin cambiar el número no debe chocar consigo mismo.
    /// Si ExistsDayAsync dejara de recibir excludeId (o el handler dejara de pasarlo), este test
    /// convertiría un guardado sin cambios en un 409 falso.
    /// </summary>
    [Fact]
    public async Task Update_sin_cambiar_el_dia_no_lanza_ConflictException()
    {
        await fixture.ResetToursAsync();
        var tourId = await CreateTourAsync(fixture);

        Guid itineraryId;
        await using (var db = fixture.CreateContext())
            itineraryId = (
                await CreateItineraryHandler(db)
                    .Handle(new CreateItineraryCommand(tourId, 1, "Día 1", null), default)
            ).Id;

        await using var db2 = fixture.CreateContext();
        var response = await UpdateItineraryHandler(db2)
            .Handle(
                new UpdateItineraryCommand(tourId, itineraryId, 1, "Día 1 editado", null),
                default
            );

        Assert.Equal(1, response.DayNumber);
        Assert.Equal("Día 1 editado", response.Title);
    }
}
