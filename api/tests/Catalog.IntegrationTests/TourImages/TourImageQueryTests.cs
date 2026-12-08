using Catalog.Application.TourImages.Dtos;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Catalog.Infrastructure.Repositories;
using I18n.Domain.Entities;
using I18n.Infrastructure.Repositories;
using Storage.Domain.ValueObjects;
using Xunit;

namespace Catalog.IntegrationTests.TourImages;

/// <summary>
/// Este archivo cubre el camino repositorio + composer directamente, no los handlers de las
/// consultas: la lógica que importa acá —el orden por (SortOrder, CreatedAt) y la resolución del
/// alt en una sola query— es la misma que usan los handlers. Los handlers en sí, incluida la
/// guarda de pertenencia de GetById, están cubiertos en TourImageHandlerGuardTests.
/// </summary>
[Collection(nameof(PostgresCollection))]
public sealed class TourImageQueryTests(PostgresFixture fixture)
{
    private static StoredFile File(string name) =>
        new($"https://cdn.test/tours/x/images/{name}", name, "image/jpeg", 1024);

    [Fact]
    public async Task El_listado_sale_ordenado_y_con_el_alt_compuesto()
    {
        await fixture.ResetTourImagesAsync();

        Guid tourId;
        Guid firstId;
        await using (var db = fixture.CreateContext())
        {
            var tour = new Tour(3, 2);
            tourId = tour.Id;

            // Se insertan desordenadas a propósito: el orden lo pone la consulta, no el INSERT.
            var second = new TourImage(tour.Id, File("b.jpg"), 1);
            var first = new TourImage(tour.Id, File("a.jpg"), 0);
            firstId = first.Id;

            db.Add(tour);
            db.AddRange(second, first);
            db.Add(
                new EntityTranslation(
                    CatalogEntityTypes.TourImage,
                    first.Id,
                    "es",
                    "altText",
                    "Playa al atardecer"
                )
            );
            await db.SaveChangesAsync();
        }

        await using var read = fixture.CreateContext();
        var entities = await new TourImageRepository(read).FindByTourAsync(tourId);
        var items = entities.Select(x => x.ToResponse()).ToList();

        var texts = await TourImageTranslationComposer.LoadAsync(
            new EntityTranslationRepository(read),
            items.Select(x => x.Id).ToList(),
            default
        );
        var composed = items.Select(item => item.Compose(texts)).ToList();

        Assert.Equal([0, 1], composed.Select(x => x.SortOrder).ToList());
        Assert.Equal(firstId, composed[0].Id);
        Assert.Equal("Playa al atardecer", composed[0].AltText);
        // Sin fila i18n el alt queda en null, no en cadena vacía: es la señal de "no hay dato".
        Assert.Null(composed[1].AltText);
    }
}
