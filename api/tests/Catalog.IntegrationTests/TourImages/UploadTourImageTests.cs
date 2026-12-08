using Catalog.Application.TourImages.Commands;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Catalog.Infrastructure.Repositories;
using I18n.Application.Services;
using I18n.Domain.Entities;
using I18n.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Exceptions;
using Storage.Abstractions;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace Catalog.IntegrationTests.TourImages;

[Collection(nameof(PostgresCollection))]
public sealed class UploadTourImageTests(PostgresFixture fixture)
{
    private static StorageFileDto Jpeg(string name) => new([1, 2, 3], name, name, "image/jpeg", 3);

    private static UploadTourImageCommandHandler Handler(
        ApplicationDbContext db,
        FakeStorageService storage
    ) =>
        new(
            db,
            new UploadTourImageCommandValidator(),
            new TourImageRepository(db),
            new TourRepository(db),
            storage,
            new EntityTranslationSync(new EntityTranslationRepository(db))
        );

    private static async Task<Guid> SeedTourAsync(PostgresFixture fixture, bool active = true)
    {
        await using var db = fixture.CreateContext();
        var tour = new Tour(3, 2);
        if (!active)
            tour.Deactivate();
        db.Add(tour);
        await db.SaveChangesAsync();
        return tour.Id;
    }

    [Fact]
    public async Task La_primera_imagen_queda_portada_y_en_orden_cero()
    {
        await fixture.ResetTourImagesAsync();
        var tourId = await SeedTourAsync(fixture);

        await using var db = fixture.CreateContext();
        var storage = new FakeStorageService();

        var response = await Handler(db, storage)
            .Handle(
                new UploadTourImageCommand(tourId, Jpeg("playa.jpg"), "Playa al atardecer"),
                default
            );

        Assert.True(response.IsCover);
        Assert.Equal(0, response.SortOrder);
        Assert.Equal("Playa al atardecer", response.AltText);

        // La ruta lleva el TourId, no el id de la imagen: el {id} de StorageBasePath lo sustituye
        // el Guid que se le pasa a UploadForEntityAsync.
        Assert.StartsWith($"tours/{tourId}/images/", Assert.Single(storage.Uploads));
    }

    [Fact]
    public async Task La_segunda_no_roba_la_portada_y_toma_el_siguiente_orden()
    {
        await fixture.ResetTourImagesAsync();
        var tourId = await SeedTourAsync(fixture);
        var storage = new FakeStorageService();

        await using (var db = fixture.CreateContext())
            await Handler(db, storage)
                .Handle(new UploadTourImageCommand(tourId, Jpeg("a.jpg"), null), default);

        await using var second = fixture.CreateContext();
        var response = await Handler(second, storage)
            .Handle(new UploadTourImageCommand(tourId, Jpeg("b.jpg"), null), default);

        Assert.False(response.IsCover);
        Assert.Equal(1, response.SortOrder);
        Assert.Null(response.AltText);
    }

    [Fact]
    public async Task Un_tour_archivado_rechaza_la_subida()
    {
        await fixture.ResetTourImagesAsync();
        var tourId = await SeedTourAsync(fixture, active: false);

        await using var db = fixture.CreateContext();

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            Handler(db, new FakeStorageService())
                .Handle(new UploadTourImageCommand(tourId, Jpeg("a.jpg"), null), default)
        );
        Assert.Equal("No se pueden agregar imágenes a un tour archivado.", ex.Message);
    }

    [Fact]
    public async Task Un_tour_inexistente_da_404()
    {
        await fixture.ResetTourImagesAsync();

        await using var db = fixture.CreateContext();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            Handler(db, new FakeStorageService())
                .Handle(new UploadTourImageCommand(Guid.NewGuid(), Jpeg("a.jpg"), null), default)
        );
    }

    [Fact]
    public async Task El_tope_por_tour_devuelve_409_y_no_sube_nada()
    {
        await fixture.ResetTourImagesAsync();
        var tourId = await SeedTourAsync(fixture);

        await using (var seed = fixture.CreateContext())
        {
            for (var i = 0; i < TourImage.MaxImagesPerTour; i++)
                seed.Add(
                    new TourImage(
                        tourId,
                        new Storage.Domain.ValueObjects.StoredFile(
                            $"https://cdn.test/tours/{tourId}/images/{i}.jpg",
                            $"{i}.jpg"
                        ),
                        i
                    )
                );
            await seed.SaveChangesAsync();
        }

        await using var db = fixture.CreateContext();
        var storage = new FakeStorageService();

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            Handler(db, storage)
                .Handle(new UploadTourImageCommand(tourId, Jpeg("extra.jpg"), null), default)
        );

        Assert.Equal(
            $"El tour ya tiene el máximo de {TourImage.MaxImagesPerTour} imágenes.",
            ex.Message
        );
        // El tope se valida ANTES de subir: nada quedó huérfano en el bucket.
        Assert.Empty(storage.Uploads);
    }

    [Fact]
    public async Task El_alt_se_escribe_en_el_locale_admin()
    {
        await fixture.ResetTourImagesAsync();
        var tourId = await SeedTourAsync(fixture);

        Guid imageId;
        await using (var db = fixture.CreateContext())
            imageId = (
                await Handler(db, new FakeStorageService())
                    .Handle(new UploadTourImageCommand(tourId, Jpeg("a.jpg"), "Playa"), default)
            ).Id;

        await using var verify = fixture.CreateContext();
        var row = await verify
            .Set<EntityTranslation>()
            .SingleAsync(e =>
                e.EntityType == CatalogEntityTypes.TourImage && e.EntityId == imageId
            );

        Assert.Equal("altText", row.Field);
        Assert.Equal("es", row.Locale);
        Assert.Equal("Playa", row.Value);
    }
}
