using Catalog.Application.Recommendations.Commands;
using Catalog.Application.TourRecommendations.Commands;
using Catalog.Application.Tours.Commands;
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
public sealed class TourRecommendationReplaceTests(PostgresFixture fixture)
{
    private static IEntityTranslationSync Sync(ApplicationDbContext db) =>
        new EntityTranslationSync(new EntityTranslationRepository(db));

    private static SetTourRecommendationsCommandHandler Handler(ApplicationDbContext db) =>
        new(
            db,
            new SetTourRecommendationsCommandValidator(),
            new TourRepository(db),
            new RecommendationRepository(db),
            new TourRecommendationRepository(db)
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

    private async Task<Guid> NewRecommendationAsync(string name)
    {
        await using var db = fixture.CreateContext();
        var handler = new CreateRecommendationCommandHandler(
            db,
            new CreateRecommendationCommandValidator(),
            new RecommendationRepository(db),
            Sync(db)
        );
        return (await handler.Handle(new CreateRecommendationCommand(name), default)).Id;
    }

    private async Task SetAsync(Guid tourId, params Guid[] ids)
    {
        await using var db = fixture.CreateContext();
        await Handler(db).Handle(new SetTourRecommendationsCommand(tourId, ids), default);
    }

    private async Task<List<TourRecommendation>> LinksOfAsync(Guid tourId)
    {
        await using var db = fixture.CreateContext();
        return await db.Set<TourRecommendation>().Where(x => x.TourId == tourId).ToListAsync();
    }

    [Fact]
    public async Task El_reemplazo_deja_exactamente_lo_pedido()
    {
        await fixture.ResetTourLinksAsync();

        var tourId = await NewTourAsync();
        var a = await NewRecommendationAsync("Bloqueador solar");
        var b = await NewRecommendationAsync("Zapatos de trekking");
        var c = await NewRecommendationAsync("Poncho de lluvia");

        await SetAsync(tourId, a, b);
        await SetAsync(tourId, b, c);

        var ids = (await LinksOfAsync(tourId)).Select(x => x.RecommendationId).ToHashSet();

        Assert.Equal(2, ids.Count);
        Assert.Contains(b, ids);
        Assert.Contains(c, ids);
        Assert.DoesNotContain(a, ids);
    }

    /// <summary>
    /// Garantía funcional: guardar el mismo conjunto deja el tour con exactamente los mismos
    /// vínculos, ni de más ni de menos ni sustituidos por otros.
    /// </summary>
    [Fact]
    public async Task Guardar_el_mismo_conjunto_lo_deja_igual()
    {
        await fixture.ResetTourLinksAsync();

        var tourId = await NewTourAsync();
        var a = await NewRecommendationAsync("Bloqueador solar");
        var b = await NewRecommendationAsync("Zapatos de trekking");

        await SetAsync(tourId, a, b);
        await SetAsync(tourId, a, b);

        var ids = (await LinksOfAsync(tourId)).Select(x => x.RecommendationId).ToHashSet();

        Assert.Equal(new HashSet<Guid> { a, b }, ids);
    }

    [Fact]
    public async Task La_lista_vacia_borra_todo()
    {
        await fixture.ResetTourLinksAsync();

        var tourId = await NewTourAsync();
        var a = await NewRecommendationAsync("Bloqueador solar");

        await SetAsync(tourId, a);
        await SetAsync(tourId);

        Assert.Empty(await LinksOfAsync(tourId));
    }

    [Fact]
    public async Task Una_recomendacion_archivada_se_rechaza()
    {
        await fixture.ResetTourLinksAsync();

        var tourId = await NewTourAsync();
        var a = await NewRecommendationAsync("Bloqueador solar");

        await using (var db = fixture.CreateContext())
        {
            var handler = new DeactivateRecommendationCommandHandler(
                db,
                new DeactivateRecommendationCommandValidator(),
                new RecommendationRepository(db)
            );
            await handler.Handle(new DeactivateRecommendationCommand(a), default);
        }

        await Assert.ThrowsAsync<NotFoundException>(() => SetAsync(tourId, a));
    }

    [Fact]
    public async Task Una_recomendacion_inexistente_se_rechaza()
    {
        await fixture.ResetTourLinksAsync();

        var tourId = await NewTourAsync();

        await Assert.ThrowsAsync<NotFoundException>(() => SetAsync(tourId, Guid.NewGuid()));
    }

    [Fact]
    public async Task Un_tour_archivado_se_rechaza()
    {
        await fixture.ResetTourLinksAsync();

        var tourId = await NewTourAsync();
        var a = await NewRecommendationAsync("Bloqueador solar");

        await using (var db = fixture.CreateContext())
        {
            var handler = new DeactivateTourCommandHandler(
                db,
                new DeactivateTourCommandValidator(),
                new TourRepository(db)
            );
            await handler.Handle(new DeactivateTourCommand(tourId), default);
        }

        await Assert.ThrowsAsync<ConflictException>(() => SetAsync(tourId, a));
    }
}
