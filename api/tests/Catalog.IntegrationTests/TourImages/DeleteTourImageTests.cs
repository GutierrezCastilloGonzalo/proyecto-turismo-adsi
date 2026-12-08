using Catalog.Application.TourImages.Commands;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Catalog.Infrastructure.Repositories;
using I18n.Application.Services;
using I18n.Domain.Entities;
using I18n.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Exceptions;
using Storage.Domain.ValueObjects;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace Catalog.IntegrationTests.TourImages;

[Collection(nameof(PostgresCollection))]
public sealed class DeleteTourImageTests(PostgresFixture fixture)
{
    private static DeleteTourImageCommandHandler Handler(ApplicationDbContext db) =>
        new(
            db,
            new DeleteTourImageCommandValidator(),
            new TourImageRepository(db),
            new EntityTranslationSync(new EntityTranslationRepository(db))
        );

    private static StoredFile File(string name) =>
        new($"https://cdn.test/tours/x/images/{name}", name, "image/jpeg", 1024);

    private async Task<(Guid TourId, List<Guid> ImageIds)> SeedAsync(int count, int coverIndex = 0)
    {
        await fixture.ResetTourImagesAsync();

        await using var db = fixture.CreateContext();
        var tour = new Tour(3, 2);
        db.Add(tour);

        var images = new List<TourImage>();
        for (var i = 0; i < count; i++)
            images.Add(new TourImage(tour.Id, File($"{i}.jpg"), i));
        images[coverIndex].MarkAsCover();
        db.AddRange(images);

        foreach (var image in images)
            db.Add(
                new EntityTranslation(
                    CatalogEntityTypes.TourImage,
                    image.Id,
                    "es",
                    "altText",
                    $"Imagen {image.SortOrder}"
                )
            );

        await db.SaveChangesAsync();
        return (tour.Id, images.Select(x => x.Id).ToList());
    }

    [Fact]
    public async Task Borrar_la_portada_promueve_la_siguiente_por_orden()
    {
        var (tourId, ids) = await SeedAsync(3);

        await using (var db = fixture.CreateContext())
            await Handler(db).Handle(new DeleteTourImageCommand(tourId, ids[0]), default);

        await using var verify = fixture.CreateContext();
        var remaining = await verify.Set<TourImage>().Where(x => x.TourId == tourId).ToListAsync();

        Assert.Equal(2, remaining.Count);
        Assert.Single(remaining, x => x.IsCover);
        Assert.True(remaining.Single(x => x.Id == ids[1]).IsCover);
    }

    [Fact]
    public async Task Borrar_una_que_no_es_portada_no_promueve_nada()
    {
        var (tourId, ids) = await SeedAsync(3, coverIndex: 1);

        await using (var db = fixture.CreateContext())
            await Handler(db).Handle(new DeleteTourImageCommand(tourId, ids[2]), default);

        await using var verify = fixture.CreateContext();
        var cover = await verify.Set<TourImage>().SingleAsync(x => x.TourId == tourId && x.IsCover);

        Assert.Equal(ids[1], cover.Id);
    }

    [Fact]
    public async Task Borrar_la_unica_imagen_deja_el_tour_sin_portada_y_sin_error()
    {
        var (tourId, ids) = await SeedAsync(1);

        await using (var db = fixture.CreateContext())
            await Handler(db).Handle(new DeleteTourImageCommand(tourId, ids[0]), default);

        await using var verify = fixture.CreateContext();

        Assert.Empty(await verify.Set<TourImage>().Where(x => x.TourId == tourId).ToListAsync());
    }

    [Fact]
    public async Task Borrar_limpia_la_traduccion_del_alt()
    {
        var (tourId, ids) = await SeedAsync(2);

        await using (var db = fixture.CreateContext())
            await Handler(db).Handle(new DeleteTourImageCommand(tourId, ids[0]), default);

        await using var verify = fixture.CreateContext();

        Assert.Empty(
            await verify
                .Set<EntityTranslation>()
                .Where(e => e.EntityType == CatalogEntityTypes.TourImage && e.EntityId == ids[0])
                .ToListAsync()
        );
    }

    [Fact]
    public async Task Una_imagen_de_otro_tour_no_se_borra_por_esta_ruta()
    {
        var (_, ids) = await SeedAsync(2);

        await using var db = fixture.CreateContext();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            Handler(db).Handle(new DeleteTourImageCommand(Guid.NewGuid(), ids[0]), default)
        );
    }
}
