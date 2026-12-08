using Catalog.Application.Services.Commands;
using Catalog.Application.Tours.Commands;
using Catalog.Application.TourServices.Commands;
using Catalog.Domain.Entities;
using Catalog.Infrastructure.Repositories;
using I18n.Application.Services;
using I18n.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Exceptions;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace Catalog.IntegrationTests.TourLinks;

[Collection(nameof(PostgresCollection))]
public sealed class TourServiceReplaceTests(PostgresFixture fixture)
{
    private static IEntityTranslationSync Sync(ApplicationDbContext db) =>
        new EntityTranslationSync(new EntityTranslationRepository(db));

    private static SetTourServicesCommandHandler Handler(ApplicationDbContext db) =>
        new(
            db,
            new SetTourServicesCommandValidator(),
            new TourRepository(db),
            new ServiceRepository(db),
            new TourServiceRepository(db)
        );

    private async Task<Guid> NewTourAsync()
    {
        await using var db = fixture.CreateContext();
        var handler = new CreateTourCommandHandler(
            db,
            new CreateTourCommandValidator(),
            new TourRepository(db),
            Sync(db)
        );
        return (await handler.Handle(new CreateTourCommand("Salkantay", null, 5, 4), default)).Id;
    }

    private async Task<Guid> NewServiceAsync(string name)
    {
        await using var db = fixture.CreateContext();
        var handler = new CreateServiceCommandHandler(
            db,
            new CreateServiceCommandValidator(),
            new ServiceRepository(db),
            Sync(db)
        );
        return (await handler.Handle(new CreateServiceCommand(name), default)).Id;
    }

    private async Task SetAsync(Guid tourId, params TourServiceLink[] links)
    {
        await using var db = fixture.CreateContext();
        await Handler(db).Handle(new SetTourServicesCommand(tourId, links), default);
    }

    private async Task<List<TourService>> LinksOfAsync(Guid tourId)
    {
        await using var db = fixture.CreateContext();
        return await db.Set<TourService>().Where(x => x.TourId == tourId).ToListAsync();
    }

    [Fact]
    public async Task El_reemplazo_deja_exactamente_lo_pedido()
    {
        await fixture.ResetTourLinksAsync();

        var tourId = await NewTourAsync();
        var a = await NewServiceAsync("Entrada");
        var b = await NewServiceAsync("Guiado");
        var c = await NewServiceAsync("Traslado");

        await SetAsync(tourId, new TourServiceLink(a, true), new TourServiceLink(b, true));
        await SetAsync(tourId, new TourServiceLink(b, true), new TourServiceLink(c, false));

        var ids = (await LinksOfAsync(tourId)).Select(x => x.ServiceId).ToHashSet();

        Assert.Equal(2, ids.Count);
        Assert.Contains(b, ids);
        Assert.Contains(c, ids);
        Assert.DoesNotContain(a, ids);
    }

    /// <summary>
    /// Garantía funcional: guardar el mismo conjunto de vínculos deja el tour tal cual estaba,
    /// sin duplicar ni perder filas.
    /// </summary>
    [Fact]
    public async Task Guardar_el_mismo_conjunto_lo_deja_igual()
    {
        await fixture.ResetTourLinksAsync();

        var tourId = await NewTourAsync();
        var a = await NewServiceAsync("Entrada");
        var b = await NewServiceAsync("Guiado");

        await SetAsync(tourId, new TourServiceLink(a, true), new TourServiceLink(b, false));
        await SetAsync(tourId, new TourServiceLink(a, true), new TourServiceLink(b, false));

        var links = await LinksOfAsync(tourId);
        Assert.Equal(2, links.Count);

        var pairs = links.Select(x => (x.ServiceId, x.IsIncluded)).ToHashSet();
        Assert.Contains((a, true), pairs);
        Assert.Contains((b, false), pairs);
    }

    [Fact]
    public async Task Cambiar_solo_el_flag_se_refleja()
    {
        await fixture.ResetTourLinksAsync();

        var tourId = await NewTourAsync();
        var a = await NewServiceAsync("Entrada");

        await SetAsync(tourId, new TourServiceLink(a, true));
        await SetAsync(tourId, new TourServiceLink(a, false));

        var link = Assert.Single(await LinksOfAsync(tourId));
        Assert.False(link.IsIncluded);
    }

    [Fact]
    public async Task La_lista_vacia_borra_todo()
    {
        await fixture.ResetTourLinksAsync();

        var tourId = await NewTourAsync();
        var a = await NewServiceAsync("Entrada");

        await SetAsync(tourId, new TourServiceLink(a, true));
        await SetAsync(tourId);

        Assert.Empty(await LinksOfAsync(tourId));
    }

    [Fact]
    public async Task Un_servicio_archivado_se_rechaza()
    {
        await fixture.ResetTourLinksAsync();

        var tourId = await NewTourAsync();
        var a = await NewServiceAsync("Entrada");

        await using (var db = fixture.CreateContext())
        {
            var handler = new DeactivateServiceCommandHandler(
                db,
                new DeactivateServiceCommandValidator(),
                new ServiceRepository(db)
            );
            await handler.Handle(new DeactivateServiceCommand(a), default);
        }

        await Assert.ThrowsAsync<NotFoundException>(() =>
            SetAsync(tourId, new TourServiceLink(a, true))
        );
    }

    [Fact]
    public async Task Un_servicio_inexistente_se_rechaza()
    {
        await fixture.ResetTourLinksAsync();

        var tourId = await NewTourAsync();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            SetAsync(tourId, new TourServiceLink(Guid.NewGuid(), true))
        );
    }

    [Fact]
    public async Task Un_tour_archivado_se_rechaza()
    {
        await fixture.ResetTourLinksAsync();

        var tourId = await NewTourAsync();
        var a = await NewServiceAsync("Entrada");

        await using (var db = fixture.CreateContext())
        {
            var handler = new DeactivateTourCommandHandler(
                db,
                new DeactivateTourCommandValidator(),
                new TourRepository(db)
            );
            await handler.Handle(new DeactivateTourCommand(tourId), default);
        }

        await Assert.ThrowsAsync<ConflictException>(() =>
            SetAsync(tourId, new TourServiceLink(a, true))
        );
    }
}
