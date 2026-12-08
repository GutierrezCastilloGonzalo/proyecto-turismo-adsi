using Catalog.Application.TourImages.Commands;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Catalog.Infrastructure.Repositories;
using I18n.Domain.Entities;
using I18n.Domain.Translatable;
using I18n.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Exceptions;
using Storage.Domain.ValueObjects;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace Catalog.IntegrationTests.TourImages;

[Collection(nameof(PostgresCollection))]
public sealed class ReorderTourImagesTests(PostgresFixture fixture)
{
    private static ReorderTourImagesCommandHandler Handler(ApplicationDbContext db) =>
        new(
            db,
            new ReorderTourImagesCommandValidator(),
            new TourImageRepository(db),
            new EntityTranslationRepository(db)
        );

    private static StoredFile File(string name) =>
        new($"https://cdn.test/tours/x/images/{name}", name, "image/jpeg", 1024);

    private async Task<(
        Guid TourId,
        List<Guid> ImageIds,
        IReadOnlyDictionary<Guid, string?> ExpectedAltTexts
    )> SeedAsync()
    {
        await fixture.ResetTourImagesAsync();

        await using var db = fixture.CreateContext();
        var tour = new Tour(3, 2);
        var images = new List<TourImage>
        {
            new(tour.Id, File("a.jpg"), 0),
            new(tour.Id, File("b.jpg"), 1),
            new(tour.Id, File("c.jpg"), 2),
        };
        images[0].MarkAsCover();
        db.Add(tour);
        db.AddRange(images);

        // Sólo la primera y la tercera imagen reciben fila de traducción: una prueba que el
        // composer encuentra y mapea el alt correcto, la otra que la ausencia de fila vuelve
        // null y no cadena vacía. La segunda queda deliberadamente sin fila.
        db.Add(
            new EntityTranslation(
                CatalogEntityTypes.TourImage,
                images[0].Id,
                TranslatableRegistry.AdminLocale,
                "altText",
                "Alt de a.jpg"
            )
        );
        db.Add(
            new EntityTranslation(
                CatalogEntityTypes.TourImage,
                images[2].Id,
                TranslatableRegistry.AdminLocale,
                "altText",
                "Alt de c.jpg"
            )
        );

        await db.SaveChangesAsync();

        var expectedAltTexts = new Dictionary<Guid, string?>
        {
            [images[0].Id] = "Alt de a.jpg",
            [images[1].Id] = null,
            [images[2].Id] = "Alt de c.jpg",
        };

        return (tour.Id, images.Select(x => x.Id).ToList(), expectedAltTexts);
    }

    [Fact]
    public async Task El_orden_recibido_se_persiste_como_cero_uno_dos()
    {
        var (tourId, ids, expectedAltTexts) = await SeedAsync();
        var reversed = ids.AsEnumerable().Reverse().ToList();

        await using (var db = fixture.CreateContext())
        {
            var response = await Handler(db)
                .Handle(new ReorderTourImagesCommand(tourId, reversed), default);

            Assert.Equal(reversed, response.Select(x => x.Id).ToList());
            Assert.Equal([0, 1, 2], response.Select(x => x.SortOrder).ToList());

            foreach (var image in response)
                Assert.Equal(expectedAltTexts[image.Id], image.AltText);
        }

        await using var verify = fixture.CreateContext();
        var persisted = await verify
            .Set<TourImage>()
            .Where(x => x.TourId == tourId)
            .OrderBy(x => x.SortOrder)
            .Select(x => x.Id)
            .ToListAsync();

        Assert.Equal(reversed, persisted);
    }

    [Fact]
    public async Task Reordenar_no_toca_la_portada()
    {
        var (tourId, ids, _) = await SeedAsync();

        await using (var db = fixture.CreateContext())
            await Handler(db)
                .Handle(
                    new ReorderTourImagesCommand(tourId, ids.AsEnumerable().Reverse().ToList()),
                    default
                );

        await using var verify = fixture.CreateContext();
        var cover = await verify.Set<TourImage>().SingleAsync(x => x.TourId == tourId && x.IsCover);

        Assert.Equal(ids[0], cover.Id);
    }

    [Fact]
    public async Task Un_conjunto_incompleto_es_rechazado()
    {
        var (tourId, ids, _) = await SeedAsync();

        await using var db = fixture.CreateContext();

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            Handler(db).Handle(new ReorderTourImagesCommand(tourId, [ids[0], ids[1]]), default)
        );
        Assert.Equal("El orden recibido no coincide con las imágenes del tour.", ex.Message);
    }

    [Fact]
    public async Task Un_id_ajeno_es_rechazado()
    {
        var (tourId, ids, _) = await SeedAsync();

        await using var db = fixture.CreateContext();

        await Assert.ThrowsAsync<ConflictException>(() =>
            Handler(db)
                .Handle(
                    new ReorderTourImagesCommand(tourId, [ids[0], ids[1], Guid.NewGuid()]),
                    default
                )
        );
    }

    [Fact]
    public async Task Un_id_repetido_es_rechazado()
    {
        var (tourId, ids, _) = await SeedAsync();

        await using var db = fixture.CreateContext();

        await Assert.ThrowsAsync<ConflictException>(() =>
            Handler(db)
                .Handle(new ReorderTourImagesCommand(tourId, [ids[0], ids[0], ids[1]]), default)
        );
    }
}
