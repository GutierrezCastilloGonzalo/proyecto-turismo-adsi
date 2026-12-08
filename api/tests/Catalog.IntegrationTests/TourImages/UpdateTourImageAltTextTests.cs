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

/// <summary>
/// El plan de la tarea 9 sólo cubrió al validador con tests unitarios y dejó sin probar las dos
/// cosas que hace el handler y que el validador no puede ver: la guarda de pertenencia
/// (TourId/ImageId cruzados) que exige el diseño para todo handler que recibe un id de imagen —
/// SetTourImageCover y DeleteTourImage sí la traen— y el contrato de UpsertAdminLocaleAsync de que
/// un alt nulo borra la fila de i18n en vez de guardar cadena vacía.
/// </summary>
[Collection(nameof(PostgresCollection))]
public sealed class UpdateTourImageAltTextTests(PostgresFixture fixture)
{
    private static UpdateTourImageAltTextCommandHandler Handler(ApplicationDbContext db) =>
        new(
            db,
            new UpdateTourImageAltTextCommandValidator(),
            new TourImageRepository(db),
            new EntityTranslationSync(new EntityTranslationRepository(db))
        );

    private static StoredFile File(string name) =>
        new($"https://cdn.test/tours/x/images/{name}", name, "image/jpeg", 1024);

    private async Task<(Guid TourId, Guid ImageId)> SeedAsync()
    {
        await fixture.ResetTourImagesAsync();

        await using var db = fixture.CreateContext();
        var tour = new Tour(3, 2);
        db.Add(tour);

        var image = new TourImage(tour.Id, File("a.jpg"), 0);
        db.Add(image);

        await db.SaveChangesAsync();
        return (tour.Id, image.Id);
    }

    [Fact]
    public async Task Una_imagen_de_otro_tour_no_se_alcanza_por_esta_ruta()
    {
        var (_, imageId) = await SeedAsync();

        await using var db = fixture.CreateContext();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            Handler(db)
                .Handle(
                    new UpdateTourImageAltTextCommand(Guid.NewGuid(), imageId, "Playa"),
                    default
                )
        );
    }

    [Fact]
    public async Task Un_alt_nulo_borra_la_fila_de_traduccion()
    {
        var (tourId, imageId) = await SeedAsync();

        await using (var seed = fixture.CreateContext())
        {
            seed.Add(
                new EntityTranslation(
                    CatalogEntityTypes.TourImage,
                    imageId,
                    "es",
                    "altText",
                    "Playa"
                )
            );
            await seed.SaveChangesAsync();
        }

        await using var db = fixture.CreateContext();
        var response = await Handler(db)
            .Handle(new UpdateTourImageAltTextCommand(tourId, imageId, null), default);

        Assert.Null(response.AltText);

        await using var verify = fixture.CreateContext();
        Assert.Empty(
            await verify
                .Set<EntityTranslation>()
                .Where(e => e.EntityType == CatalogEntityTypes.TourImage && e.EntityId == imageId)
                .ToListAsync()
        );
    }
}
