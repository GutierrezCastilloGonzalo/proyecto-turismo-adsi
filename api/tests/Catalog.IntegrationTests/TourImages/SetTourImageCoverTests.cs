using Catalog.Application.TourImages.Commands;
using Catalog.Domain.Entities;
using Catalog.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Exceptions;
using Storage.Domain.ValueObjects;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace Catalog.IntegrationTests.TourImages;

[Collection(nameof(PostgresCollection))]
public sealed class SetTourImageCoverTests(PostgresFixture fixture)
{
    private static SetTourImageCoverCommandHandler Handler(ApplicationDbContext db) =>
        new(db, new SetTourImageCoverCommandValidator(), new TourImageRepository(db));

    private static StoredFile File(string name) =>
        new($"https://cdn.test/tours/x/images/{name}", name, "image/jpeg", 1024);

    /// <summary>Siembra un tour con dos imágenes; la primera es la portada.</summary>
    private async Task<(Guid TourId, Guid CoverId, Guid OtherId)> SeedAsync()
    {
        await fixture.ResetTourImagesAsync();

        await using var db = fixture.CreateContext();
        var tour = new Tour(3, 2);
        var cover = new TourImage(tour.Id, File("a.jpg"), 0);
        cover.MarkAsCover();
        var other = new TourImage(tour.Id, File("b.jpg"), 1);
        db.AddRange(tour, cover, other);
        await db.SaveChangesAsync();

        return (tour.Id, cover.Id, other.Id);
    }

    [Fact]
    public async Task El_swap_mueve_la_portada_sin_violar_el_indice()
    {
        var (tourId, coverId, otherId) = await SeedAsync();

        await using (var db = fixture.CreateContext())
        {
            var response = await Handler(db)
                .Handle(new SetTourImageCoverCommand(tourId, otherId), default);
            Assert.True(response.IsCover);
        }

        await using var verify = fixture.CreateContext();
        var images = await verify.Set<TourImage>().Where(x => x.TourId == tourId).ToListAsync();

        Assert.Single(images, x => x.IsCover);
        Assert.True(images.Single(x => x.Id == otherId).IsCover);
        Assert.False(images.Single(x => x.Id == coverId).IsCover);
    }

    /// <summary>
    /// El estado final (IsCover == true, mismo Id) no alcanza para probar el no-op: si se borrara la
    /// guarda temprana del handler, la ejecución caería a GetCoverAsync, que con el mismo DbContext
    /// devuelve —por el identity map de EF— la misma instancia rastreada que target. ClearCover +
    /// MarkAsCover sobre esa única instancia terminan en IsCover == true con el mismo Id, así que el
    /// test pasaría igual sin la guarda. Lo único que distingue un camino del otro es UpdatedAt:
    /// ambas mutaciones llaman TouchUpdatedAt, así que sin la guarda la columna se reescribe con un
    /// instante posterior; con la guarda, no se toca nada y vuelve a leerse idéntica a la sembrada.
    /// </summary>
    [Fact]
    public async Task Marcar_la_que_ya_es_portada_es_idempotente()
    {
        var (tourId, coverId, _) = await SeedAsync();

        DateTimeOffset? updatedAtBeforeHandle;
        await using (var read = fixture.CreateContext())
        {
            updatedAtBeforeHandle = await read.Set<TourImage>()
                .Where(x => x.Id == coverId)
                .Select(x => x.UpdatedAt)
                .SingleAsync();
        }

        await using (var db = fixture.CreateContext())
        {
            var response = await Handler(db)
                .Handle(new SetTourImageCoverCommand(tourId, coverId), default);

            Assert.True(response.IsCover);
            Assert.Equal(coverId, response.Id);
        }

        await using var verify = fixture.CreateContext();
        var updatedAtAfterHandle = await verify
            .Set<TourImage>()
            .Where(x => x.Id == coverId)
            .Select(x => x.UpdatedAt)
            .SingleAsync();

        Assert.Equal(updatedAtBeforeHandle, updatedAtAfterHandle);
    }

    [Fact]
    public async Task Una_imagen_de_otro_tour_no_se_alcanza_por_esta_ruta()
    {
        var (_, _, otherId) = await SeedAsync();

        await using var db = fixture.CreateContext();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            Handler(db).Handle(new SetTourImageCoverCommand(Guid.NewGuid(), otherId), default)
        );
    }
}
